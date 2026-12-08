using System.ComponentModel.DataAnnotations;

namespace GatewayYarp.API.Configuration;

public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    [Required]
    public string ServiceName { get; init; } = "GatewayYarp";

    [Required]
    public string ServiceNamespace { get; init; } = "MicrosservicosSaaS";

    [Required]
    [Url]
    public string OtlpEndpoint { get; init; } = "http://localhost:4317";

    [Required]
    public string Protocol { get; init; } = "Grpc";

    [Range(0.0, 1.0)]
    public double SamplingRatio { get; init; } = 1.0;

    [Range(100, 30000)]
    public int ExportTimeoutMilliseconds { get; init; } = 5000;

    public bool Enabled { get; init; }
}
