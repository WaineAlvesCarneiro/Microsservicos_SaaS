using Identity.Domain.Constants;
using Identity.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Identity.Infrastructure.Security;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.Extensions.Hosting;

namespace Identity.Infrastructure.ServicesJWT;

public sealed class TokenService : IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly RSA _privateKey;
    private readonly SigningCredentials _signingCredentials;

    public TokenService(IConfiguration configuration, IHostEnvironment environment)
    {
        _configuration = configuration;
        _privateKey = JwtRsaKeyLoader.LoadPrivateKey(
            configuration["Jwt:PrivateKeyFile"],
            environment.ContentRootPath);
        _signingCredentials = new SigningCredentials(new RsaSecurityKey(_privateKey), SecurityAlgorithms.RsaSha256);
    }

    public string GenerateToken(string username, TipoRole role, long tenancyId, bool primeiroAcesso, TipoUserAtivo userAtivo, TipoTenancyAtivo tenancyAtiva, int tokenVersion)
    {
        var claims = GerarClaims(username, role, tenancyId, primeiroAcesso, userAtivo, tenancyAtiva, tokenVersion);
        var tokenDescriptor = GerarTokenDescriptor(_configuration, claims, _signingCredentials);
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private static List<Claim> GerarClaims(string username, TipoRole role, long tenancyId, bool primeiroAcesso, TipoUserAtivo userAtivo, TipoTenancyAtivo tenancyAtiva, int tokenVersion)
    {
        return
        [
            new(AuthClaims.Subject, username),
            new(AuthClaims.JwtId, Guid.NewGuid().ToString("N")),
            new(AuthClaims.Role, role.ToString()),
            new(AuthClaims.TenancyId, tenancyId.ToString()),
            new(AuthClaims.PrimeiroAcesso, primeiroAcesso.ToString().ToLowerInvariant()),
            new(AuthClaims.StatusAtivo, userAtivo.ToString()),
            new(AuthClaims.TenancyAtiva, tenancyAtiva.ToString()),
            new(AuthClaims.TokenVersion, tokenVersion.ToString())
        ];
    }

    private static SecurityTokenDescriptor GerarTokenDescriptor(
        IConfiguration configuration,
        List<Claim> claims,
        SigningCredentials signingCredentials)
    {
        var expireMinutes = double.TryParse(configuration["Jwt:ExpireMinutes"], out var value) && value > 0 ? value : 15;
        var issuedAt = DateTime.UtcNow;

        return new SecurityTokenDescriptor
        {
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Subject = new ClaimsIdentity(claims),
            Expires = issuedAt.AddMinutes(expireMinutes),
            Audience = configuration["Jwt:Audience"],
            Issuer = configuration["Jwt:Issuer"],
            SigningCredentials = signingCredentials
        };
    }

    public void Dispose() => _privateKey.Dispose();
}
