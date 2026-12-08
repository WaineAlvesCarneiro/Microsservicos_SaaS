using Identity.Domain.Constants;
using Identity.Domain.Enums;
using Identity.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Identity.Infrastructure.Security;

namespace Identity.Infrastructure.Configs;

public static class SecurityConfig
{
    private static readonly string[] RolesPermitidas =
    [
        TipoRole.Suporte.ToString(),
        TipoRole.Sindico.ToString(),
        TipoRole.Porteiro.ToString()
    ];

    public static void AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience are required.");

        var key = JwtRsaKeyLoader.LoadPublicKey(
            configuration["Jwt:PublicKeyFile"],
            environment.ContentRootPath);
        using (var privateKey = JwtRsaKeyLoader.LoadPrivateKey(
                   configuration["Jwt:PrivateKeyFile"],
                   environment.ContentRootPath))
        {
            if (!JwtRsaKeyLoader.MatchesPublicKey(privateKey, key))
                throw new InvalidOperationException("JWT private and public keys do not form a matching RSA key pair.");
        }

        services.AddAuthentication(options =>
        {
            ConfigureAuthenticationSchemes(options);
        })
        .AddJwtBearer(options =>
        {
            ConfigureJwtBearerOptions(options, configuration, key);
        });
    }

    private static void ConfigureAuthenticationSchemes(AuthenticationOptions options)
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    }

    private static void ConfigureJwtBearerOptions(JwtBearerOptions options, IConfiguration configuration, RSA key)
    {
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.TokenValidationParameters = BuildTokenValidationParameters(configuration, key);
        options.Events = BuildJwtBearerEvents();
    }

    private static TokenValidationParameters BuildTokenValidationParameters(IConfiguration configuration, RSA key)
    {
        return new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new RsaSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = configuration["Jwt:Audience"],
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.Zero,
            NameClaimType = AuthClaims.Subject,
            RoleClaimType = AuthClaims.Role
        };
    }

    private static JwtBearerEvents BuildJwtBearerEvents()
    {
        return new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<JwtBearerEvents>>();
                logger.LogWarning("Falha na autenticação: {Exception}", context.Exception.Message);
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<JwtBearerEvents>>();
                var principal = context.Principal;
                var username = principal?.FindFirst(AuthClaims.Subject)?.Value;
                var jwtId = principal?.FindFirst(AuthClaims.JwtId)?.Value;
                var issuedAtClaim = principal?.FindFirst(AuthClaims.IssuedAt)?.Value;
                var versionClaim = principal?.FindFirst(AuthClaims.TokenVersion)?.Value;
                var roleClaim = principal?.FindFirst(AuthClaims.Role)?.Value;
                var userStatusClaim = principal?.FindFirst(AuthClaims.StatusAtivo)?.Value;
                var tenancyStatusClaim = principal?.FindFirst(AuthClaims.TenancyAtiva)?.Value;
                var tenancyIdClaim = principal?.FindFirst(AuthClaims.TenancyId)?.Value;

                if (string.IsNullOrWhiteSpace(username) ||
                    string.IsNullOrWhiteSpace(jwtId) ||
                    !long.TryParse(issuedAtClaim, out var issuedAt) ||
                    issuedAt < 0 || issuedAt > DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                    !int.TryParse(versionClaim, out var tokenVersion) ||
                    tokenVersion < 0 ||
                    string.IsNullOrWhiteSpace(roleClaim) ||
                    string.IsNullOrWhiteSpace(userStatusClaim) ||
                    string.IsNullOrWhiteSpace(tenancyStatusClaim) ||
                    !long.TryParse(tenancyIdClaim, out var tokenTenancyId) ||
                    tokenTenancyId <= 0)
                {
                    logger.LogWarning("JWT rejeitado por ausência de identidade ou versão válida.");
                    context.Fail("Token version claim is missing or invalid.");
                    return;
                }

                var dbContext = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var currentAuthState = await dbContext.AuthUsers
                    .AsNoTracking()
                    .Where(user => user.UserName == username)
                    .Select(user => new
                    {
                        user.TokenVersion,
                        user.Ativo,
                        user.TenancyAtiva,
                        user.TenancyId,
                        user.Role,
                        TenancyStatus = user.Tenancy!.Ativo
                    })
                    .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

                if (currentAuthState is null ||
                    currentAuthState.TokenVersion != tokenVersion ||
                    currentAuthState.Ativo != TipoUserAtivo.Ativo ||
                    currentAuthState.TenancyAtiva != TipoTenancyAtivo.Ativo ||
                    currentAuthState.TenancyStatus != TipoTenancyAtivo.Ativo ||
                    !string.Equals(currentAuthState.Ativo.ToString(), userStatusClaim, StringComparison.Ordinal) ||
                    !string.Equals(currentAuthState.TenancyAtiva.ToString(), tenancyStatusClaim, StringComparison.Ordinal) ||
                    currentAuthState.TenancyId != tokenTenancyId ||
                    !string.Equals(currentAuthState.Role.ToString(), roleClaim, StringComparison.Ordinal))
                {
                    logger.LogWarning("JWT rejeitado por estado de autorização desatualizado para o usuário {User}.", username);
                    context.Fail("Access token has been invalidated.");
                    return;
                }

                logger.LogDebug("Token validado para usuário: {User}", username);
            }
        };
    }

    public static void AddAppAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminPolicy", policy =>
            {
                policy.RequireRole(RolesPermitidas);
                UsuarioAtivo()(policy);
            });

            options.AddPolicy("SuportePolicy", policy =>
            {
                policy.RequireRole(TipoRole.Suporte.ToString());
                UsuarioAtivo()(policy);
            });

            options.AddPolicy("TenancyAdmin", policy =>
            {
                policy.RequireRole(TipoRole.Suporte.ToString());
                UsuarioAtivo()(policy);
            });

            options.AddPolicy("PermitirTrocaSenha", policy =>
            {
                policy.RequireRole(RolesPermitidas);
                UsuarioInativo()(policy);
            });
        });
    }

    private static Action<AuthorizationPolicyBuilder> UsuarioAtivo()
    {
        return policy =>
        {
            policy.RequireClaim(AuthClaims.PrimeiroAcesso, AuthClaims.FalseValue);
            policy.RequireClaim(AuthClaims.StatusAtivo, AuthClaims.StatusAtivoValue);
            policy.RequireClaim(AuthClaims.TenancyAtiva, AuthClaims.StatusAtivoValue);
        };
    }

    private static Action<AuthorizationPolicyBuilder> UsuarioInativo()
    {
        return policy =>
        {
            policy.RequireClaim(AuthClaims.PrimeiroAcesso, AuthClaims.TrueValue);
            policy.RequireClaim(AuthClaims.StatusAtivo, AuthClaims.StatusAtivoValue);
            policy.RequireClaim(AuthClaims.TenancyAtiva, AuthClaims.StatusAtivoValue);
        };
    }
}
