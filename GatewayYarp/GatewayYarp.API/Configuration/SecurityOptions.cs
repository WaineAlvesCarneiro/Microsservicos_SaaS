using System.ComponentModel.DataAnnotations;

namespace GatewayYarp.API.Configuration;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    [Range(1024, 104857600)]
    public long RequestBodySizeBytes { get; init; } = 1_048_576;

    [Range(1024, 104857600)]
    public long ResponseBodySizeBytes { get; init; } = 10_485_760;

    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string CorrelationIdHeaderName { get; init; } = "X-Correlation-ID";

    [Range(1, 128)]
    public int MaxCorrelationIdLength { get; init; } = 128;

    [Range(1, 100000)]
    public int RateLimitPermitLimit { get; init; } = 100;

    [Range(1, 86400)]
    public int RateLimitWindowSeconds { get; init; } = 60;

    [Range(0, 10000)]
    public int RateLimitQueueLimit { get; init; } = 0;

    public string[] AllowedCorsOrigins { get; init; } = [];

    public string[] AllowedCorsMethods { get; init; } = ["GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS"];

    public string[] AllowedCorsHeaders { get; init; } = ["Authorization", "Content-Type", "X-Correlation-ID"];
}
