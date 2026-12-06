using MessagingService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MessagingService.Worker.HostedServices;

public sealed class MessagingDatabaseHostedService(
    IServiceScopeFactory scopeFactory,
    IConfiguration _configuration,
    ILogger<MessagingDatabaseHostedService> logger)
    : IHostedService
{
    private const int MaxAttempts = 10;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(15);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await WaitForIdentityAsync(cancellationToken);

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
                logger.LogWarning("Messaging database initialization failed (attempt {Attempt}/{MaxAttempts}); retrying. ErrorType={ErrorType}",
                    attempt,
                    MaxAttempts,
                    exception.GetType().Name);

                await Task.Delay(RetryDelay, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogCritical("Messaging database initialization failed. ErrorType={ErrorType}", exception.GetType().Name);
                throw;
            }
        }
    }

    private async Task WaitForIdentityAsync(CancellationToken cancellationToken)
    {
        using var client = new HttpClient();
        var identityBaseUrl = _configuration["IdentityService:BaseUrl"];

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var response = await client.GetAsync($"{identityBaseUrl}/health", cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    logger.LogInformation("Identity API is healthy.");
                    return;
                }
            }
            catch
            {
            }

            logger.LogWarning("Identity API is not ready yet. Attempt {Attempt}/{MaxAttempts}.",
                attempt,
                MaxAttempts);

            await Task.Delay(RetryDelay, cancellationToken);
        }

        throw new InvalidOperationException("Identity API did not become healthy.");
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}