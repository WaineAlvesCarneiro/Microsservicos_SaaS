using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public class RefreshTokenRepository(ApplicationDbContext context) : IRefreshTokenRepository
{
    private readonly ApplicationDbContext _context = context;

    public async Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await _context.RefreshTokens
            .Include(x => x.AuthUser)
                .ThenInclude(user => user.Tenancy)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
    }

    public async Task CreateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        await _context.RefreshTokens.AddAsync(refreshToken, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TryRotateAsync(RefreshToken usedToken, RefreshToken replacement, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var executionStrategy = _context.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync<(RefreshToken UsedToken, RefreshToken Replacement, DateTime UtcNow), bool>(
            (usedToken, replacement, utcNow),
            async (_, state, token) =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(token);
                var updatedRows = await _context.RefreshTokens
                    .Where(x => x.Id == state.UsedToken.Id &&
                                x.RevokedAtUtc == null &&
                                x.ReplacedByTokenHash == null &&
                                x.ExpiresAtUtc > state.UtcNow)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.RevokedAtUtc, state.UtcNow)
                        .SetProperty(x => x.ReplacedByTokenHash, state.Replacement.TokenHash), token);

                if (updatedRows != 1)
                {
                    await transaction.RollbackAsync(token);
                    return false;
                }

                await _context.RefreshTokens.AddAsync(state.Replacement, token);
                await _context.SaveChangesAsync(token);
                await transaction.CommitAsync(token);
                return true;
            },
            verifySucceeded: null,
            cancellationToken: cancellationToken);
    }

    public async Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var tokens = await _context.RefreshTokens
            .Where(x => x.FamilyId == familyId && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
            token.Revoke(utcNow: utcNow);

        await _context.SaveChangesAsync(cancellationToken);
    }

}
