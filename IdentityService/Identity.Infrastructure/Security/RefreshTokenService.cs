using System.Security.Cryptography;
using Identity.Application.Helpers;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Microsoft.Extensions.Configuration;

namespace Identity.Infrastructure.ServicesJWT;

public class RefreshTokenService(IRefreshTokenRepository repository, IConfiguration configuration)
{
    private readonly IRefreshTokenRepository _repository = repository;
    private readonly IConfiguration _configuration = configuration;

    public async Task<string> CreateAsync(AuthUser user, CancellationToken cancellationToken = default)
    {
        return await CreateAsync(user, Guid.NewGuid(), cancellationToken);
    }

    public async Task<(AuthUser User, string RefreshToken)?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var tokenHash = RefreshTokenHasher.Hash(refreshToken);
        var usedToken = await _repository.GetByHashAsync(tokenHash, cancellationToken);

        if (usedToken?.AuthUser is null)
            return null;

        if (usedToken.AuthUser.Ativo != Identity.Domain.Enums.TipoUserAtivo.Ativo ||
            usedToken.AuthUser.TenancyAtiva != Identity.Domain.Enums.TipoTenancyAtivo.Ativo ||
            usedToken.AuthUser.Tenancy?.Ativo != Identity.Domain.Enums.TipoTenancyAtivo.Ativo)
        {
            await _repository.RevokeFamilyAsync(usedToken.FamilyId, cancellationToken);
            return null;
        }

        if (usedToken.ReplacedByTokenHash is not null || usedToken.RevokedAtUtc is not null)
        {
            await _repository.RevokeFamilyAsync(usedToken.FamilyId, cancellationToken);
            return null;
        }

        if (usedToken.ExpiresAtUtc <= DateTime.UtcNow)
        {
            await _repository.RevokeFamilyAsync(usedToken.FamilyId, cancellationToken);
            return null;
        }

        var replacementPlainText = GenerateToken();
        var replacement = CreateReplacement(usedToken, replacementPlainText);
        var rotated = await _repository.TryRotateAsync(usedToken, replacement, cancellationToken);

        if (!rotated)
        {
            await _repository.RevokeFamilyAsync(usedToken.FamilyId, cancellationToken);
            return null;
        }

        return (usedToken.AuthUser, replacementPlainText);
    }

    private async Task<string> CreateAsync(AuthUser user, Guid familyId, CancellationToken cancellationToken)
    {
        var plainText = GenerateToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            AuthUserId = user.Id,
            AuthUser = user,
            TokenHash = RefreshTokenHasher.Hash(plainText),
            FamilyId = familyId,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(GetExpireDays())
        };

        await _repository.CreateAsync(refreshToken, cancellationToken);
        return plainText;
    }

    private RefreshToken CreateReplacement(RefreshToken usedToken, string? plainText = null)
    {
        plainText ??= GenerateToken();

        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            AuthUserId = usedToken.AuthUserId,
            AuthUser = usedToken.AuthUser,
            TokenHash = RefreshTokenHasher.Hash(plainText),
            FamilyId = usedToken.FamilyId,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(GetExpireDays())
        };
    }

    private int GetExpireDays()
    {
        return int.TryParse(_configuration["Jwt:RefreshExpireDays"], out var value) && value > 0
            ? value
            : 7;
    }

    private static string GenerateToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(64)).ToLowerInvariant();
    }

}
