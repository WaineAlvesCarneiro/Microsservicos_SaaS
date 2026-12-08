using GatewayYarp.API.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace GatewayYarp.API.HealthChecks;

public sealed class IdentityServiceHealthCheck(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    IOptions<IdentityServiceHealthCheckOptions> options,
    ILogger<IdentityServiceHealthCheck> logger) : IHealthCheck
{
    public const string HttpClientName = "IdentityServiceHealthCheck";
    private const string DestinationAddressConfigurationKey =
        "ReverseProxy:Clusters:identity:Destinations:identity-api:Address";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var address = configuration[DestinationAddressConfigurationKey];
        if (!Uri.TryCreate(address, UriKind.Absolute, out var destination) ||
            !(string.Equals(destination.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
              string.Equals(destination.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            logger.LogWarning("IdentityService health check failed because its destination address is missing or invalid.");
            return HealthCheckResult.Unhealthy("IdentityService destination address is missing or invalid.");
        }

        var healthAddress = new Uri($"{destination.ToString().TrimEnd('/')}/health/ready");

        try
        {
            using var response = await httpClientFactory
                .CreateClient(HttpClientName)
                .GetAsync(healthAddress, cancellationToken);

            if (response.IsSuccessStatusCode)
                return HealthCheckResult.Healthy("IdentityService health endpoint responded successfully.");

            logger.LogWarning(
                "IdentityService health endpoint returned HTTP {StatusCode}.",
                (int)response.StatusCode);
            return HealthCheckResult.Unhealthy(
                $"IdentityService health endpoint responded with HTTP {(int)response.StatusCode}.");
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                exception,
                "IdentityService health check timed out after {TimeoutSeconds} seconds.",
                options.Value.TimeoutSeconds);
            return HealthCheckResult.Unhealthy(
                $"IdentityService health check timed out after {options.Value.TimeoutSeconds} seconds.",
                exception);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "IdentityService health endpoint is unreachable.");
            return HealthCheckResult.Unhealthy("IdentityService health endpoint is unreachable.", exception);
        }
    }
}
