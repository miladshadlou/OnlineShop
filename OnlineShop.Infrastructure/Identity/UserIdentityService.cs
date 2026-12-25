
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Infrastructure.Persistence;

namespace OnlineShop.Infrastructure.Identity;

public sealed class UserIdentityService : IUserIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly OnlineShopDbContext _dbContext;

    private const string CustomerRole = "Customer";

    public UserIdentityService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        OnlineShopDbContext dbContext)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _dbContext = dbContext;
    }

    public async Task<IdentityOperationResult> CreateUserAsync(
        string userName,
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var user = new ApplicationUser
        {
            UserName = userName.Trim(),
            Email = email.Trim()
        };

        // Create user
        var createResult = await _userManager.CreateAsync(
            user,
            password);

        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: createResult.Errors
                    .Select(error => error.Description)
                    .ToArray());
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Assign default role
        var roleResult = await _userManager.AddToRoleAsync(
            user,
            CustomerRole);

        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(CancellationToken.None);

            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: roleResult.Errors
                    .Select(error => error.Description)
                    .ToArray());
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Commit transaction
        await transaction.CommitAsync(cancellationToken);

        return new IdentityOperationResult(
            Succeeded: true,
            UserId: user.Id,
            Errors: Array.Empty<string>());
    }

    public async Task<IdentityAuthenticationResult> AuthenticateAsync(
    string identifier,
    string password,
    CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Find user by email or username
        var normalizedIdentifier = identifier.Trim();

        ApplicationUser? user;

        if (normalizedIdentifier.Contains('@'))
        {
            user = await _userManager.FindByEmailAsync(
                normalizedIdentifier);
        }
        else
        {
            user = await _userManager.FindByNameAsync(
                normalizedIdentifier);
        }

        // User not found
        if (user == null)
        {
            return new IdentityAuthenticationResult(
                Succeeded: false,
                IsLockedOut: false,
                IsNotAllowed: false,
                UserId: null,
                UserName: null,
                Email: null,
                Roles: Array.Empty<string>());
        }

        // Capture initial security stamp
        var initialSecurityStamp =
            await _userManager.GetSecurityStampAsync(user);

        // Check password and lockout
        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        // Authentication failed
        if (!result.Succeeded)
        {
            return new IdentityAuthenticationResult(
                Succeeded: false,
                IsLockedOut: result.IsLockedOut,
                IsNotAllowed: result.IsNotAllowed,
                UserId: null,
                UserName: null,
                Email: null,
                Roles: Array.Empty<string>());
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Read the latest security stamp directly from database
        var currentSecurityStamp = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == user.Id)
            .Select(x => x.SecurityStamp)
            .SingleOrDefaultAsync(cancellationToken);

        // Reject authentication if security stamp changed
        if (currentSecurityStamp == null ||
            !string.Equals(
                initialSecurityStamp,
                currentSecurityStamp,
                StringComparison.Ordinal))
        {
            return new IdentityAuthenticationResult(
                Succeeded: false,
                IsLockedOut: false,
                IsNotAllowed: false,
                UserId: null,
                UserName: null,
                Email: null,
                Roles: Array.Empty<string>());
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Get user roles
        var roles = await _userManager.GetRolesAsync(user);

        cancellationToken.ThrowIfCancellationRequested();

        // Authentication succeeded
        return new IdentityAuthenticationResult(
            Succeeded: true,
            IsLockedOut: false,
            IsNotAllowed: false,
            UserId: user.Id,
            UserName: user.UserName,
            Email: user.Email,
            Roles: roles.ToArray(),
            SecurityStamp: initialSecurityStamp);
    }

    public async Task<IdentityAuthenticationResult> GetUserForTokenAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        cancellationToken.ThrowIfCancellationRequested();

        // Find user by ID
        var user = await _userManager.FindByIdAsync(userId);

        // User not found
        if (user == null)
        {
            return new IdentityAuthenticationResult(
                Succeeded: false,
                IsLockedOut: false,
                IsNotAllowed: false,
                UserId: null,
                UserName: null,
                Email: null,
                Roles: Array.Empty<string>());
        }

        // Check whether user is locked out
        var isLockedOut = await _userManager.IsLockedOutAsync(user);

        if (isLockedOut)
        {
            return new IdentityAuthenticationResult(
                Succeeded: false,
                IsLockedOut: true,
                IsNotAllowed: false,
                UserId: null,
                UserName: null,
                Email: null,
                Roles: Array.Empty<string>());
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Check whether user is allowed to sign in
        var canSignIn = await _signInManager.CanSignInAsync(user);

        if (!canSignIn)
        {
            return new IdentityAuthenticationResult(
                Succeeded: false,
                IsLockedOut: false,
                IsNotAllowed: true,
                UserId: null,
                UserName: null,
                Email: null,
                Roles: Array.Empty<string>());
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Get current user roles
        var roles = await _userManager.GetRolesAsync(user);

        cancellationToken.ThrowIfCancellationRequested();

        // Return current user information
        return new IdentityAuthenticationResult(
            Succeeded: true,
            IsLockedOut: false,
            IsNotAllowed: false,
            UserId: user.Id,
            UserName: user.UserName,
            Email: user.Email,
            Roles: roles.ToArray());
    }

    public async Task<IdentityOperationResult> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(currentPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(newPassword);

        cancellationToken.ThrowIfCancellationRequested();

        // Find user
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: new[] { "کاربر موردنظر پیدا نشد." });
        }

        // Change password
        var result = await _userManager.ChangePasswordAsync(
            user,
            currentPassword,
            newPassword);

        return new IdentityOperationResult(
            Succeeded: result.Succeeded,
            UserId: result.Succeeded ? user.Id : null,
            Errors: result.Errors
                .Select(error => error.Description)
                .ToArray());
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        cancellationToken.ThrowIfCancellationRequested();

        // Find user by email
        var user = await _userManager.FindByEmailAsync(email.Trim());

        // User not found
        if (user == null)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Generate password reset token
        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<IdentityOperationResult> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(newPassword);

        cancellationToken.ThrowIfCancellationRequested();

        // Find user by email
        var user = await _userManager.FindByEmailAsync(email.Trim());

        // User not found
        if (user == null)
        {
            return new IdentityOperationResult(
                Succeeded: false,
                UserId: null,
                Errors: new[] { "درخواست بازنشانی رمز عبور معتبر نیست." });
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Reset password using Identity
        var result = await _userManager.ResetPasswordAsync(
            user,
            token,
            newPassword);

        return new IdentityOperationResult(
            Succeeded: result.Succeeded,
            UserId: result.Succeeded ? user.Id : null,
            Errors: result.Errors
                .Select(error => error.Description)
                .ToArray());
    }
}
