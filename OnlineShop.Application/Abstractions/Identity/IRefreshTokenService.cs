namespace OnlineShop.Application.Abstractions.Identity;

public interface IRefreshTokenService
{
    // Issue initial refresh token
    Task<RefreshTokenIssueResult> CreateAsync(
        string userId,
        string expectedSecurityStamp,
        CancellationToken cancellationToken = default);

    // Rotate existing refresh token
    Task<RefreshTokenRotationResult> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    // Revoke token family (Logout)
    Task<bool> RevokeAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    // Revoke all refresh tokens belonging to a user
    Task<int> RevokeAllForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);
}