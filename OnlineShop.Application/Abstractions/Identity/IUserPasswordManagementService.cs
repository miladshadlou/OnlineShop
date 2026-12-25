namespace OnlineShop.Application.Abstractions.Identity;

public interface IUserPasswordManagementService
{
    Task<IdentityOperationResult> ChangePasswordAndRevokeSessionsAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<IdentityOperationResult> ResetPasswordAndRevokeSessionsAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);
}