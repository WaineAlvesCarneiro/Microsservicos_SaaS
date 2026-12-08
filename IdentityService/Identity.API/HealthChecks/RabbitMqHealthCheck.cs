using Identity.Infrastructure.Messaging.Configurations;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Identity.API.HealthChecks;

public sealed class RabbitMqHealthCheck(IOptions<RabbitMqSettings> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
            AutomaticRecoveryEnabled = false
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);

        return connection.IsOpen
            ? HealthCheckResult.Healthy("RabbitMQ is reachable.")
            : HealthCheckResult.Unhealthy("RabbitMQ connection is not open.");
    }
}
