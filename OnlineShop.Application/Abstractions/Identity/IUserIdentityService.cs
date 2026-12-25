namespace OnlineShop.Application.Abstractions.Identity;

public interface IUserIdentityService
{
    Task<IdentityOperationResult> CreateUserAsync(
        string userName,
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<IdentityAuthenticationResult> AuthenticateAsync(
        string identifier,
        string password,
        CancellationToken cancellationToken = default);

    Task<IdentityAuthenticationResult> GetUserForTokenAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<IdentityOperationResult> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<string?> GeneratePasswordResetTokenAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<IdentityOperationResult> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);
}