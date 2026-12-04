using Identity.Infrastructure.Messaging.Configurations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;

namespace Identity.Infrastructure.Messaging;

public class RabbitMQService : IDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMQService> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private readonly SemaphoreSlim _publishLock = new(1, 1);

    public RabbitMQService(
        IOptions<RabbitMqSettings> settings,
        ILogger<RabbitMQService> logger)
    {
        _logger = logger;
        _settings = settings.Value;

        _factory = new ConnectionFactory()
        {
            HostName = _settings.Host,
            UserName = _settings.UserName,
            Password = _settings.Password,
            Port = _settings.Port,
            AutomaticRecoveryEnabled = true
        };
    }

    public async Task PublishOutboxMessageAsync(string json, Guid messageId, CancellationToken cancellationToken)
    {
        await _publishLock.WaitAsync(cancellationToken);
        try
        {
            var channel = await GetChannelAsync();
            var properties = new BasicProperties
            {
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = messageId.ToString()
            };

            await GerarBasicPublish(channel, Encoding.UTF8.GetBytes(json), properties);
            _logger.LogInformation("[RabbitMQ] Outbox message {MessageId} published to {Queue}", messageId, _settings.QueueName);
        }
        finally
        {
            _publishLock.Release();
        }
    }

    private async Task GerarBasicPublish(IChannel channel, byte[] body, BasicProperties properties)
    {
        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: _settings.QueueName,
            mandatory: true,
            basicProperties: properties,
            body: body);
    }

    private async Task<IChannel> GetChannelAsync()
    {
        if (_channel is { IsOpen: true }) return _channel;

        await _connectionLock.WaitAsync();

        try
        {
            if (_channel is { IsOpen: true }) return _channel;

            _logger.LogInformation("Estabelecendo nova conexão com RabbitMQ em {Host}...", _settings.Host);

            _connection = await _factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync(new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true));

            await GerarQueueDeclare();

            return _channel;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private async Task GerarQueueDeclare() {
        _logger.LogInformation(
            "[RabbitMQ] Criando Exchange {Exchange} e Queue {Queue}",
            _settings.DeadLetterExchange,
            _settings.QueueName);

        await _channel!.ExchangeDeclareAsync(
            exchange: _settings.DeadLetterExchange,
            type: ExchangeType.Direct,
            durable: true);

        await _channel!.QueueDeclareAsync(
            queue: _settings.DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false);

        await _channel.QueueBindAsync(
            queue: _settings.DeadLetterQueue,
            exchange: _settings.DeadLetterExchange,
            routingKey: _settings.QueueName);

        await _channel.QueueDeclareAsync(
            queue: _settings.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
            { "x-dead-letter-exchange", _settings.DeadLetterExchange },
            { "x-dead-letter-routing-key", _settings.QueueName }
            });
    }

    public void Dispose()
    {
        _channel?.CloseAsync().GetAwaiter().GetResult();
        _connection?.CloseAsync().GetAwaiter().GetResult();
        _channel?.Dispose();
        _connection?.Dispose();
        _connectionLock.Dispose();
        _publishLock.Dispose();
        GC.SuppressFinalize(this);
    }
}