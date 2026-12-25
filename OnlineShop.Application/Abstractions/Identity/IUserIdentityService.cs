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
}