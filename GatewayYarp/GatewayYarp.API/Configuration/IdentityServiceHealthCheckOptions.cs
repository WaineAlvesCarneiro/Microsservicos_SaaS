using System.ComponentModel.DataAnnotations;

namespace GatewayYarp.API.Configuration;

public sealed class IdentityServiceHealthCheckOptions
{
    public const string SectionName = "HealthChecks:IdentityService";

    [Range(1, 30)]
    public int TimeoutSeconds { get; init; } = 3;
}
