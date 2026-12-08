using System.ComponentModel.DataAnnotations;

namespace GatewayYarp.API.Configuration;

public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    [Required]
    [Url]
    public string PublicBaseUrl { get; init; } = "http://localhost:5005";
}
