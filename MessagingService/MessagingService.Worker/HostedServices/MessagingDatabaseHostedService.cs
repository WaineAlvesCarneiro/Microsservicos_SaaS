using MessagingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MessagingService.Worker.HostedServices;

public sealed class MessagingDatabaseHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<MessagingDatabaseHostedService> logger) : IHostedService
{
    private const int MaxAttempts = 5;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(15);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<MessagingDbContext>();
                await context.Database.MigrateAsync(cancellationToken);
                logger.LogInformation("Messaging database is ready.");
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (attempt < MaxAttempts && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    "Messaging database initialization failed (attempt {Attempt}/{MaxAttempts}); retrying. ErrorType={ErrorType}",
                    attempt,
                    MaxAttempts,
                    exception.GetType().Name);
                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogCritical(
                    "Messaging database initialization failed. ErrorType={ErrorType}",
                    exception.GetType().Name);
                throw;
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
