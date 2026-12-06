using System.Text.Json;
using MessagingService.Application.DTOs;
using MessagingService.Application.Interfaces;
using MessagingService.Application.UseCases.SendEmail;
using MessagingService.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MessagingService.Infrastructure.RabbitMQ;

public sealed class EmailQueueConsumer(
    RabbitMqConnectionFactory connectionFactory,
    IOptions<RabbitMqOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<EmailQueueConsumer> logger) : IMessageConsumer
{
    private readonly RabbitMqOptions _settings = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task ConsumeAsync(CancellationToken cancellationToken)
    {
        var connection = await connectionFactory.GetConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await DeclareTopologyAsync(channel, cancellationToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _settings.PrefetchCount,
            global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            if (cancellationToken.IsCancellationRequested)
                return;

            try
            {
                if (delivery.Body.Length > 128 * 1024)
                    throw new InvalidDataException("Payload de e-mail excede o tamanho permitido.");

                var message = JsonSerializer.Deserialize<EmailMessageDto>(delivery.Body.ToArray(), JsonOptions)
                    ?? throw new InvalidDataException("Payload de e-mail vazio.");

                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<SendEmailHandler>();
                await handler.HandleAsync(new SendEmailCommand(message), cancellationToken);
                await channel.BasicAckAsync(
                    delivery.DeliveryTag,
                    multiple: false,
                    cancellationToken: cancellationToken);
                logger.LogInformation("Mensagem de e-mail processada. DeliveryTag={DeliveryTag}", delivery.DeliveryTag);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                logger.LogInformation("Processamento da mensagem de e-mail cancelado durante o encerramento.");
            }
            catch (Exception exception)
            {
                //logger.LogError(
                //    "Falha ao processar mensagem de e-mail; enviada à dead-letter queue. DeliveryTag={DeliveryTag}, ErrorType={ErrorType}",
                //    delivery.DeliveryTag,
                //    exception.GetType().Name);

                logger.LogError(
                    exception,
                    "Falha SMTP. Tipo={Type}. Mensagem={Message}. Inner={Inner}",
                    exception.GetType().Name,
                    exception.Message,
                    exception.InnerException?.Message);
                await channel.BasicNackAsync(
                    delivery.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: CancellationToken.None);
            }
        };

        var consumerTag = await channel.BasicConsumeAsync(
            queue: _settings.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        logger.LogInformation("Consumer RabbitMQ ativo para a fila {QueueName}.", _settings.QueueName);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            if (channel.IsOpen)
                await channel.BasicCancelAsync(consumerTag, cancellationToken: CancellationToken.None);
        }
    }

    private async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: _settings.DeadLetterExchange,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: _settings.DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: _settings.DeadLetterQueue,
            exchange: _settings.DeadLetterExchange,
            routingKey: _settings.QueueName,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: _settings.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = _settings.DeadLetterExchange,
                ["x-dead-letter-routing-key"] = _settings.QueueName
            },
            cancellationToken: cancellationToken);
    }
}
