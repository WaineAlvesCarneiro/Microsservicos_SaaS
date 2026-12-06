using System.Text.Json.Nodes;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Identity.API.HostedServices;

public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    RabbitMQService rabbitMq,
    IOutboxPayloadProtector payloadProtector,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var dispatched = await DispatchOneAsync(stoppingToken);
                if (!dispatched)
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError("Outbox dispatch failed. ErrorType={ErrorType}", exception.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task<bool> DispatchOneAsync(CancellationToken cancellationToken)
    {
        var leaseToken = Guid.NewGuid().ToString("N");
        var now = DateTime.UtcNow;
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await context.Database.ExecuteSqlInterpolatedAsync($@"
UPDATE TOP (1) [dbo].[OutboxMessages] WITH (UPDLOCK, READPAST, ROWLOCK)
SET [LeaseToken] = {leaseToken}, [LeaseUntilUtc] = {now.Add(LeaseDuration)}
WHERE [ProcessedAtUtc] IS NULL
  AND ([NextAttemptAtUtc] IS NULL OR [NextAttemptAtUtc] <= {now})
  AND ([LeaseUntilUtc] IS NULL OR [LeaseUntilUtc] < {now});", cancellationToken);

        var message = await context.OutboxMessages.SingleOrDefaultAsync(
            item => item.LeaseToken == leaseToken, cancellationToken);
        if (message is null)
            return false;

        var originalPayload = message.Payload;
        try
        {
            var payload = JsonNode.Parse(payloadProtector.Unprotect(message.Payload)) as JsonObject
                ?? throw new InvalidDataException("Outbox payload must be a JSON object.");
            if (message.TenancyId is not null)
                payload["tenancyId"] = message.TenancyId.Value;

            await rabbitMq.PublishOutboxMessageAsync(payload.ToJsonString(), message.Id, cancellationToken);
            message.ProcessedAtUtc = DateTime.UtcNow;
            message.Payload = "{}";
            message.LeaseToken = null;
            message.LeaseUntilUtc = null;
            message.LastErrorType = null;
            message.NextAttemptAtUtc = null;
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            message.ProcessedAtUtc = null;
            message.Payload = originalPayload;
            message.AttemptCount++;
            message.LastErrorType = exception.GetType().Name;
            message.LeaseToken = null;
            message.LeaseUntilUtc = null;
            var delaySeconds = Math.Min(300, Math.Pow(2, Math.Min(message.AttemptCount, 8)));
            message.NextAttemptAtUtc = DateTime.UtcNow.AddSeconds(delaySeconds);
            await context.SaveChangesAsync(cancellationToken);
            logger.LogError(
                "Outbox message {MessageId} dispatch failed. Attempt={AttemptCount}, ErrorType={ErrorType}",
                message.Id,
                message.AttemptCount,
                exception.GetType().Name);
            return true;
        }
    }
}
