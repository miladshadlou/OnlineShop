
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Infrastructure.Persistence;

namespace OnlineShop.Infrastructure.Identity;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly OnlineShopDbContext _dbContext;
    private readonly RefreshTokenOptions _options;

    public RefreshTokenService(
        OnlineShopDbContext dbContext,
        IOptions<RefreshTokenOptions> options)
    {
        _dbContext = dbContext;
        _options = options.Value;
    }

    // Create initial refresh token
    public async Task<RefreshTokenIssueResult> CreateAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTime.UtcNow;

        // Create a new token family
        var tokenFamilyId = Guid.NewGuid();

        var familyExpiresAtUtc = now.AddDays(
            _options.AbsoluteLifetimeDays);

        var expiresAtUtc = GetTokenExpiration(
            now,
            familyExpiresAtUtc);

        // Generate raw refresh token
        var refreshToken = RefreshTokenCryptography.GenerateToken();

        var tokenHash = RefreshTokenCryptography.HashToken(
            refreshToken);

        // Create RefreshToken entity
        var tokenEntity = new RefreshToken(
            userId,
            tokenHash,
            tokenFamilyId,
            now,
            expiresAtUtc,
            familyExpiresAtUtc);

        // Save token hash
        _dbContext.RefreshTokens.Add(tokenEntity);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Return raw token only to client
        return new RefreshTokenIssueResult(
            RefreshToken: refreshToken,
            ExpiresAtUtc: expiresAtUtc,
            FamilyExpiresAtUtc: familyExpiresAtUtc);
    }

    // Rotate existing refresh token
    public async Task<RefreshTokenRotationResult> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsValidTokenFormat(refreshToken))
        {
            return Failure(RefreshTokenFailureReason.Invalid);
        }

        var tokenHash = RefreshTokenCryptography.HashToken(
            refreshToken);

        // Find existing token
        var existingToken = await _dbContext.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                cancellationToken);

        if (existingToken == null)
        {
            return Failure(RefreshTokenFailureReason.Invalid);
        }

        var now = DateTime.UtcNow;

        // Detect reuse of an already rotated token
        if (existingToken.RevokedAtUtc.HasValue)
        {
            if (existingToken.ReplacedByTokenHash != null)
            {
                await RevokeFamilyAsync(
                    existingToken.TokenFamilyId,
                    now,
                    cancellationToken);

                return Failure(
                    RefreshTokenFailureReason.ReuseDetected);
            }

            return Failure(RefreshTokenFailureReason.Revoked);
        }

        // Database DateTime values may have Unspecified Kind.
        // Their stored values represent UTC.
        var familyExpiresAtUtc = DateTime.SpecifyKind(
            existingToken.FamilyExpiresAtUtc,
            DateTimeKind.Utc);

        var currentTokenExpiresAtUtc = DateTime.SpecifyKind(
            existingToken.ExpiresAtUtc,
            DateTimeKind.Utc);

        // Check absolute family expiration
        if (familyExpiresAtUtc <= now)
        {
            return Failure(
                RefreshTokenFailureReason.FamilyExpired);
        }

        // Check individual token expiration
        if (currentTokenExpiresAtUtc <= now)
        {
            return Failure(RefreshTokenFailureReason.Expired);
        }

        // Generate replacement token
        var newRefreshToken = RefreshTokenCryptography.GenerateToken();

        var newTokenHash = RefreshTokenCryptography.HashToken(
            newRefreshToken);

        var newExpiresAtUtc = GetTokenExpiration(
            now,
            familyExpiresAtUtc);

        var replacementToken = new RefreshToken(
            existingToken.UserId,
            newTokenHash,
            existingToken.TokenFamilyId,
            now,
            newExpiresAtUtc,
            familyExpiresAtUtc);

        var affectedRows = 0;

        // Atomically revoke old token and insert replacement
        await using (var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken))
        {
            // Conditional update prevents concurrent rotation
            affectedRows = await _dbContext.RefreshTokens
                .Where(x =>
                    x.Id == existingToken.Id &&
                    x.RevokedAtUtc == null &&
                    x.ExpiresAtUtc > now &&
                    x.FamilyExpiresAtUtc > now)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.RevokedAtUtc, now)
                        .SetProperty(
                            x => x.ReplacedByTokenHash,
                            newTokenHash),
                    cancellationToken);

            if (affectedRows > 0)
            {
                _dbContext.RefreshTokens.Add(replacementToken);

                await _dbContext.SaveChangesAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return new RefreshTokenRotationResult(
                    Succeeded: true,
                    UserId: existingToken.UserId,
                    RefreshToken: newRefreshToken,
                    ExpiresAtUtc: newExpiresAtUtc,
                    FailureReason: RefreshTokenFailureReason.None);
            }

            // Another request may have already rotated this token.
            await transaction.RollbackAsync(CancellationToken.None);
        }

        // Transaction has been disposed before checking the latest state.
        return await ResolveFailedRotationAsync(
            existingToken.Id,
            now,
            cancellationToken);
    }

    // Revoke all tokens belonging to the same family
    public async Task<bool> RevokeAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsValidTokenFormat(refreshToken))
        {
            return false;
        }

        var tokenHash = RefreshTokenCryptography.HashToken(
            refreshToken);

        var existingToken = await _dbContext.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                cancellationToken);

        if (existingToken == null)
        {
            return false;
        }

        var affectedRows = await RevokeFamilyAsync(
            existingToken.TokenFamilyId,
            DateTime.UtcNow,
            cancellationToken);

        return affectedRows > 0;
    }

    // Resolve a failed conditional rotation
    private async Task<RefreshTokenRotationResult>
        ResolveFailedRotationAsync(
            Guid tokenId,
            DateTime now,
            CancellationToken cancellationToken)
    {
        var currentToken = await _dbContext.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == tokenId,
                cancellationToken);

        if (currentToken == null)
        {
            return Failure(RefreshTokenFailureReason.Invalid);
        }

        // Detect concurrent reuse
        if (currentToken.RevokedAtUtc.HasValue)
        {
            if (currentToken.ReplacedByTokenHash != null)
            {
                await RevokeFamilyAsync(
                    currentToken.TokenFamilyId,
                    now,
                    cancellationToken);

                return Failure(
                    RefreshTokenFailureReason.ReuseDetected);
            }

            return Failure(RefreshTokenFailureReason.Revoked);
        }

        var familyExpiresAtUtc = DateTime.SpecifyKind(
            currentToken.FamilyExpiresAtUtc,
            DateTimeKind.Utc);

        var tokenExpiresAtUtc = DateTime.SpecifyKind(
            currentToken.ExpiresAtUtc,
            DateTimeKind.Utc);

        if (familyExpiresAtUtc <= now)
        {
            return Failure(
                RefreshTokenFailureReason.FamilyExpired);
        }

        if (tokenExpiresAtUtc <= now)
        {
            return Failure(RefreshTokenFailureReason.Expired);
        }

        return Failure(RefreshTokenFailureReason.Invalid);
    }

    // Revoke all active tokens in a family
    private Task<int> RevokeFamilyAsync(
        Guid tokenFamilyId,
        DateTime revokedAtUtc,
        CancellationToken cancellationToken)
    {
        return _dbContext.RefreshTokens
            .Where(x =>
                x.TokenFamilyId == tokenFamilyId &&
                x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAtUtc,
                    revokedAtUtc),
                cancellationToken);
    }

    // Calculate expiration without exceeding family lifetime
    private DateTime GetTokenExpiration(
        DateTime now,
        DateTime familyExpiresAtUtc)
    {
        var idleExpiresAtUtc = now.AddDays(
            _options.IdleLifetimeDays);

        return idleExpiresAtUtc < familyExpiresAtUtc
            ? idleExpiresAtUtc
            : familyExpiresAtUtc;
    }

    // Validate generated Base64Url token format
    private static bool IsValidTokenFormat(string? token)
    {
        if (token is null || token.Length != 43)
            return false;

        foreach (var character in token)
        {
            var isValidCharacter =
                (character >= 'A' && character <= 'Z') ||
                (character >= 'a' && character <= 'z') ||
                (character >= '0' && character <= '9') ||
                character == '-' ||
                character == '_';

            if (!isValidCharacter)
                return false;
        }

        return true;
    }

    // Create a failed rotation result
    private static RefreshTokenRotationResult Failure(
        RefreshTokenFailureReason reason)
    {
        return new RefreshTokenRotationResult(
            Succeeded: false,
            UserId: null,
            RefreshToken: null,
            ExpiresAtUtc: null,
            FailureReason: reason);
    }
}
