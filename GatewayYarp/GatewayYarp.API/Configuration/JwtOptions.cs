using System.ComponentModel.DataAnnotations;

namespace GatewayYarp.API.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    public string PublicKeyFile { get; init; } = string.Empty;
}
