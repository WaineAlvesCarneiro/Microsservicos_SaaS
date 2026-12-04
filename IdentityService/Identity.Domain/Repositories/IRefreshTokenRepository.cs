using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task CreateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    Task<bool> TryRotateAsync(RefreshToken usedToken, RefreshToken replacement, CancellationToken cancellationToken = default);
    Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken = default);
}
