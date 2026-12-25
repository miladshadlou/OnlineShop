
namespace OnlineShop.Infrastructure.Identity;

public sealed class RefreshToken
{
    // EF Core constructor
    private RefreshToken()
    {
    }

    public Guid Id { get; private set; }

    public string UserId { get; private set; } = null!;

    public string TokenHash { get; private set; } = null!;

    public Guid TokenFamilyId { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime ExpiresAtUtc { get; private set; }

    public DateTime FamilyExpiresAtUtc { get; private set; }

    public DateTime? RevokedAtUtc { get; private set; }

    public string? ReplacedByTokenHash { get; private set; }

    public RefreshToken(
        string userId,
        string tokenHash,
        Guid tokenFamilyId,
        DateTime createdAtUtc,
        DateTime expiresAtUtc,
        DateTime familyExpiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        if (tokenFamilyId == Guid.Empty)
            throw new ArgumentException(
                "Token family ID cannot be empty.",
                nameof(tokenFamilyId));

        EnsureUtc(createdAtUtc, nameof(createdAtUtc));
        EnsureUtc(expiresAtUtc, nameof(expiresAtUtc));
        EnsureUtc(familyExpiresAtUtc, nameof(familyExpiresAtUtc));

        if (expiresAtUtc <= createdAtUtc)
            throw new ArgumentException(
                "Token expiration must be after creation.");

        if (familyExpiresAtUtc <= createdAtUtc)
            throw new ArgumentException(
                "Family expiration must be after creation.");

        if (expiresAtUtc > familyExpiresAtUtc)
            throw new ArgumentException(
                "Token expiration cannot exceed family expiration.");

        Id = Guid.NewGuid();
        UserId = userId;
        TokenHash = tokenHash;
        TokenFamilyId = tokenFamilyId;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        FamilyExpiresAtUtc = familyExpiresAtUtc;
    }

    public bool IsActiveAt(DateTime utcNow)
    {
        EnsureUtc(utcNow, nameof(utcNow));

        return RevokedAtUtc == null &&
               ExpiresAtUtc > utcNow &&
               FamilyExpiresAtUtc > utcNow;
    }

    public void Revoke(
        DateTime revokedAtUtc,
        string? replacedByTokenHash = null)
    {
        EnsureUtc(revokedAtUtc, nameof(revokedAtUtc));

        if (RevokedAtUtc.HasValue)
            throw new InvalidOperationException(
                "Refresh token has already been revoked.");

        if (replacedByTokenHash != null &&
            string.IsNullOrWhiteSpace(replacedByTokenHash))
        {
            throw new ArgumentException(
                "Replacement token hash cannot be empty.",
                nameof(replacedByTokenHash));
        }

        RevokedAtUtc = revokedAtUtc;
        ReplacedByTokenHash = replacedByTokenHash;
    }

    private static void EnsureUtc(
        DateTime dateTime,
        string paramName)
    {
        if (dateTime.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "DateTime must be in UTC.",
                paramName);
        }
    }
}
