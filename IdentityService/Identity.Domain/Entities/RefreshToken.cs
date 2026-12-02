namespace Identity.Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid AuthUserId { get; set; }
    public virtual AuthUser AuthUser { get; set; } = null!;
    public required string TokenHash { get; set; }
    public Guid FamilyId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive(DateTime utcNow) =>
        RevokedAtUtc is null &&
        ReplacedByTokenHash is null &&
        ExpiresAtUtc > utcNow;

    public void Revoke(string? replacedByTokenHash = null, DateTime? utcNow = null)
    {
        RevokedAtUtc = utcNow ?? DateTime.UtcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
