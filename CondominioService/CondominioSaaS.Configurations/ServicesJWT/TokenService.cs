using CondominioSaaS.Domain.Constants;
using CondominioSaaS.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace CondominioSaaS.Configurations.ServicesJWT;

public class TokenService(IConfiguration configuration)
{
    private readonly IConfiguration _configuration = configuration;

    public string GenerateToken(string username, TipoRole role, long? tenancyId, bool primeiroAcesso, TipoUserAtivo userAtivo, TipoTenancyAtivo tenancyAtiva)
    {
        var claims = GerarClaims(username, role, primeiroAcesso, userAtivo, tenancyAtiva);

        if (tenancyId.HasValue) claims.Add(new Claim(AuthClaims.TenancyId, tenancyId.Value.ToString()));

        var tokenDescriptor = GerarTokenDescriptor(_configuration, claims);

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private static List<Claim> GerarClaims(string username, TipoRole role, bool primeiroAcesso, TipoUserAtivo userAtivo, TipoTenancyAtivo tenancyAtiva)
    {
        return
        [
            new(ClaimTypes.Name, username),
            new(ClaimTypes.Role, role.ToString()),
            new(AuthClaims.PrimeiroAcesso, primeiroAcesso.ToString().ToLower()),
            new(AuthClaims.StatusAtivo, userAtivo.ToString()),
            new(AuthClaims.TenancyAtiva, tenancyAtiva.ToString())
        ];
    }

    private static SecurityTokenDescriptor GerarTokenDescriptor(IConfiguration _configuration, List<Claim> claims)
    {
        var expireMinutes = double.TryParse(_configuration["Jwt:ExpireMinutes"], out var res) && res > 0 ? res : 15;

        return new SecurityTokenDescriptor
        {
            NotBefore = DateTime.UtcNow,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expireMinutes),
            Audience = _configuration["Jwt:Audience"],
            Issuer = _configuration["Jwt:Issuer"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_configuration["Jwt:Key"]!)),
                    SecurityAlgorithms.HmacSha256Signature)
        };
    }
}
