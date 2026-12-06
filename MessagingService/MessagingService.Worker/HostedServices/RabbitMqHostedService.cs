using MessagingService.Application.Interfaces;

namespace MessagingService.Worker.HostedServices;

public sealed class RabbitMqHostedService(
    IMessageConsumer messageConsumer,
    ILogger<RabbitMqHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await messageConsumer.ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    "RabbitMQ consumer stopped unexpectedly. ErrorType={ErrorType}; retrying in 5 seconds.",
                    exception.GetType().Name);

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
