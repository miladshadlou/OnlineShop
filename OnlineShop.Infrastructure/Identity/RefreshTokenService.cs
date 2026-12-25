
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
        string expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedSecurityStamp);

        cancellationToken.ThrowIfCancellationRequested();

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        // Acquire exclusive lock for this user
        await AcquireUserLockAsync(
            userId,
            cancellationToken);

        // Read the latest security stamp directly from database
        var currentSecurityStamp = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => x.SecurityStamp)
            .SingleOrDefaultAsync(cancellationToken);

        // Reject token issuance if security stamp has changed
        if (currentSecurityStamp == null ||
            !string.Equals(
                expectedSecurityStamp,
                currentSecurityStamp,
                StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException(
                "User authentication is no longer valid.");
        }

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

        // Commit transaction
        await transaction.CommitAsync(cancellationToken);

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

        // Detect reuse of an already rotated token
        if (existingToken.RevokedAtUtc.HasValue)
        {
            if (existingToken.ReplacedByTokenHash != null)
            {
                await RevokeFamilyWithUserLockAsync(
                    existingToken.TokenFamilyId,
                    existingToken.UserId,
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

        DateTime rotationTimeUtc;

        // Atomically revoke old token and insert replacement
        await using (var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken))
        {
            // Acquire exclusive lock for this user
            await AcquireUserLockAsync(
                existingToken.UserId,
                cancellationToken);

            // Capture current time after acquiring the lock
            rotationTimeUtc = DateTime.UtcNow;

            // Check absolute family expiration
            if (familyExpiresAtUtc <= rotationTimeUtc)
            {
                await transaction.RollbackAsync(CancellationToken.None);

                return Failure(
                    RefreshTokenFailureReason.FamilyExpired);
            }

            // Check individual token expiration
            if (currentTokenExpiresAtUtc <= rotationTimeUtc)
            {
                await transaction.RollbackAsync(CancellationToken.None);

                return Failure(RefreshTokenFailureReason.Expired);
            }

            // Generate replacement token
            var newRefreshToken =
                RefreshTokenCryptography.GenerateToken();

            var newTokenHash =
                RefreshTokenCryptography.HashToken(newRefreshToken);

            var newExpiresAtUtc = GetTokenExpiration(
                rotationTimeUtc,
                familyExpiresAtUtc);

            var replacementToken = new RefreshToken(
                existingToken.UserId,
                newTokenHash,
                existingToken.TokenFamilyId,
                rotationTimeUtc,
                newExpiresAtUtc,
                familyExpiresAtUtc);

            // Conditional update prevents concurrent rotation
            var affectedRows = await _dbContext.RefreshTokens
                .Where(x =>
                    x.Id == existingToken.Id &&
                    x.RevokedAtUtc == null &&
                    x.ExpiresAtUtc > rotationTimeUtc &&
                    x.FamilyExpiresAtUtc > rotationTimeUtc)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.RevokedAtUtc,
                            rotationTimeUtc)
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

            // Another request may have already rotated or revoked this token.
            await transaction.RollbackAsync(CancellationToken.None);
        }

        // Transaction has been disposed before checking the latest state.
        return await ResolveFailedRotationAsync(
            existingToken.Id,
            rotationTimeUtc,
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

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        // Acquire exclusive lock for this user
        await AcquireUserLockAsync(
            existingToken.UserId,
            cancellationToken);

        var affectedRows = await RevokeFamilyAsync(
            existingToken.TokenFamilyId,
            DateTime.UtcNow,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return affectedRows > 0;
    }

    // Revoke all refresh tokens belonging to a user
    public async Task<int> RevokeAllForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        cancellationToken.ThrowIfCancellationRequested();

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        // Acquire exclusive lock for this user
        await AcquireUserLockAsync(
            userId,
            cancellationToken);

        var revokedAtUtc = DateTime.UtcNow;

        var affectedRows = await _dbContext.RefreshTokens
            .Where(x =>
                x.UserId == userId &&
                x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAtUtc,
                    revokedAtUtc),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return affectedRows;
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
                await RevokeFamilyWithUserLockAsync(
                    currentToken.TokenFamilyId,
                    currentToken.UserId,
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

    // Revoke a token family using the user's exclusive lock
    private async Task<int> RevokeFamilyWithUserLockAsync(
        Guid tokenFamilyId,
        string userId,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        await AcquireUserLockAsync(
            userId,
            cancellationToken);

        var revokedAtUtc = DateTime.UtcNow;

        var affectedRows = await RevokeFamilyAsync(
            tokenFamilyId,
            revokedAtUtc,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return affectedRows;
    }

    // Acquire an exclusive transaction-owned lock for a user
    private async Task AcquireUserLockAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (_dbContext.Database.CurrentTransaction == null)
        {
            throw new InvalidOperationException(
                "User lock must be acquired inside an active transaction.");
        }

        var resource = $"OnlineShop:RefreshTokens:User:{userId}";

        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            DECLARE @LockResult int;

            EXEC @LockResult = sys.sp_getapplock
                @Resource = {resource},
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 15000;

            IF @LockResult < 0
            BEGIN
                THROW 51000, 'Could not acquire refresh token user lock.', 1;
            END;
            """,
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
