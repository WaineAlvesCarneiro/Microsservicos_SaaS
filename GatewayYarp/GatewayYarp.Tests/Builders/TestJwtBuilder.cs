using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GatewayYarp.API.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace GatewayYarp.Tests.Builders;

internal sealed class TestJwtBuilder
{
    private static readonly RSA TestPrivateKey = RSA.Create(2048);
    private static readonly RSA AlternatePrivateKey = RSA.Create(2048);
    private static readonly string PublicKeyFilePath = CreatePublicKeyFile();

    public const string Issuer = "GatewayYarp.Tests";
    public const string Audience = "GatewayYarp.Tests.Client";
    public static string PublicKeyFile => PublicKeyFilePath;

    private readonly List<Claim> _claims =
    [
        new(GatewayClaimNames.Subject, "test-user"),
        new(GatewayClaimNames.JwtId, Guid.NewGuid().ToString("N")),
        new(GatewayClaimNames.IssuedAt, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
        new(GatewayClaimNames.Role, "Suporte"),
        new(GatewayClaimNames.TenantId, "42"),
        new(GatewayClaimNames.FirstAccess, GatewayClaimNames.FirstAccessCompletedValue),
        new(GatewayClaimNames.UserActive, GatewayClaimNames.ActiveValue),
        new(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue),
        new(GatewayClaimNames.TokenVersion, "0")
    ];

    private string _issuer = Issuer;
    private string _audience = Audience;
    private DateTime? _expires = DateTime.UtcNow.AddMinutes(5);
    private RSA? _signingKey = TestPrivateKey;
    private bool _useHmac;

    public TestJwtBuilder WithIssuer(string issuer)
    {
        _issuer = issuer;
        return this;
    }

    public TestJwtBuilder WithAudience(string audience)
    {
        _audience = audience;
        return this;
    }

    public TestJwtBuilder Expired()
    {
        _expires = DateTime.UtcNow.AddMinutes(-5);
        return this;
    }

    public TestJwtBuilder Unsigned()
    {
        _signingKey = null;
        return this;
    }

    public TestJwtBuilder WithDifferentSigningKey()
    {
        _signingKey = AlternatePrivateKey;
        return this;
    }

    public TestJwtBuilder WithHmacSha256()
    {
        _useHmac = true;
        return this;
    }

    public TestJwtBuilder WithRole(string role)
    {
        _claims.RemoveAll(claim => claim.Type == GatewayClaimNames.Role);
        _claims.Add(new Claim(GatewayClaimNames.Role, role));
        return this;
    }

    public TestJwtBuilder WithoutClaim(string claimType)
    {
        _claims.RemoveAll(claim => claim.Type == claimType);
        return this;
    }

    public TestJwtBuilder WithClaim(string claimType, string value)
    {
        _claims.RemoveAll(claim => claim.Type == claimType);
        _claims.Add(new Claim(claimType, value));
        return this;
    }

    public string Build()
    {
        SigningCredentials? credentials = _signingKey is null
            ? null
            : _useHmac
                ? new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes("test-only-hmac-key-for-rejection")),
                    SecurityAlgorithms.HmacSha256Signature)
                : new SigningCredentials(new RsaSecurityKey(_signingKey), SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(
            _issuer,
            _audience,
            _claims,
            notBefore: DateTime.UtcNow.AddMinutes(-10),
            expires: _expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string CreatePublicKeyFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"gateway-rs256-{Guid.NewGuid():N}.pem");
        File.WriteAllText(path, TestPrivateKey.ExportSubjectPublicKeyInfoPem());
        return path;
    }
}
