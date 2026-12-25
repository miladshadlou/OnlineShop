
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Infrastructure.Persistence;

namespace OnlineShop.Infrastructure.Identity;

public sealed class UserPasswordManagementService
    : IUserPasswordManagementService
{
    private readonly OnlineShopDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserPasswordManagementService(
        OnlineShopDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<IdentityOperationResult>
        ChangePasswordAndRevokeSessionsAsync(
            string userId,
            string currentPassword,
            string newPassword,
            CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(newPassword);

        cancellationToken.ThrowIfCancellationRequested();

        // Start shared transaction
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        // Acquire exclusive lock before changing password
        await AcquireUserLockAsync(
            userId,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        // Find user
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: new[] { "کاربر موردنظر پیدا نشد." });
        }

        // Change password using Identity
        var result = await _userManager.ChangePasswordAsync(
            user,
            currentPassword,
            newPassword);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return CreateResult(result, null);
        }

        // Revoke all active refresh tokens
        await RevokeAllActiveTokensAsync(userId);

        // Commit both operations together
        await transaction.CommitAsync(CancellationToken.None);

        return new IdentityOperationResult(
            Succeeded: true,
            UserId: user.Id,
            Errors: Array.Empty<string>());
    }

    public async Task<IdentityOperationResult>
        ResetPasswordAndRevokeSessionsAsync(
            string email,
            string token,
            string newPassword,
            CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(newPassword);

        cancellationToken.ThrowIfCancellationRequested();

        // Normalize email using Identity
        var normalizedEmail = _userManager.NormalizeEmail(
            email.Trim());

        // Find user ID without tracking
        var userId = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.NormalizedEmail == normalizedEmail)
            .Select(x => x.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (userId == null)
        {
            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: new[] { "درخواست بازنشانی رمز عبور معتبر نیست." });
        }

        // Start shared transaction
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        // Acquire exclusive lock before resetting password
        await AcquireUserLockAsync(
            userId,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        // Reload user after acquiring lock
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: new[] { "درخواست بازنشانی رمز عبور معتبر نیست." });
        }

        // Reset password using Identity
        var result = await _userManager.ResetPasswordAsync(
            user,
            token,
            newPassword);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return CreateResult(result, null);
        }

        // Revoke all active refresh tokens
        await RevokeAllActiveTokensAsync(userId);

        // Commit both operations together
        await transaction.CommitAsync(CancellationToken.None);

        return new IdentityOperationResult(
            Succeeded: true,
            UserId: user.Id,
            Errors: Array.Empty<string>());
    }

    // Revoke all active refresh tokens
    private async Task<int> RevokeAllActiveTokensAsync(
        string userId)
    {
        var revokedAtUtc = DateTime.UtcNow;

        return await _dbContext.RefreshTokens
            .Where(x =>
                x.UserId == userId &&
                x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAtUtc,
                    revokedAtUtc),
                CancellationToken.None);
    }

    // Acquire the same exclusive transaction-owned lock
    // used by RefreshTokenService
    private async Task AcquireUserLockAsync(
        string userId,
        CancellationToken cancellationToken)
    {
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

    // Convert IdentityResult to Application result
    private static IdentityOperationResult CreateResult(
        IdentityResult result,
        string? userId)
    {
        return new IdentityOperationResult(
            Succeeded: result.Succeeded,
            UserId: result.Succeeded ? userId : null,
            Errors: result.Errors
                .Select(error => error.Description)
                .ToArray());
    }
}
