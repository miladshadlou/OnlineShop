namespace OnlineShop.Application.Abstractions.Identity;

public interface IRefreshTokenService
{
    // Issue initial refresh token
    Task<RefreshTokenIssueResult> CreateAsync(
        string userId,
        CancellationToken cancellationToken = default);

    // Rotate existing refresh token
    Task<RefreshTokenRotationResult> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    // Revoke token family (Logout)
    Task<bool> RevokeAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}