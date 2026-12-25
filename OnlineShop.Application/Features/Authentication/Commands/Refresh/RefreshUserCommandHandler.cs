
using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Commands.Refresh;

public sealed class RefreshUserCommandHandler
    : ICommandHandler<RefreshUserCommand, AuthResponseDto>
{
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IUserIdentityService _userIdentityService;
    private readonly IJwtTokenService _jwtTokenService;

    public RefreshUserCommandHandler(
        IRefreshTokenService refreshTokenService,
        IUserIdentityService userIdentityService,
        IJwtTokenService jwtTokenService)
    {
        _refreshTokenService = refreshTokenService;
        _userIdentityService = userIdentityService;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponseDto> Handle(
        RefreshUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Rotate refresh token
        var rotationResult = await _refreshTokenService.RotateAsync(
            command.RefreshToken,
            cancellationToken);

        // Validate rotation result
        if (!rotationResult.Succeeded ||
            string.IsNullOrWhiteSpace(rotationResult.UserId) ||
            string.IsNullOrWhiteSpace(rotationResult.RefreshToken) ||
            !rotationResult.ExpiresAtUtc.HasValue)
        {
            throw new UnauthorizedAccessException(
                "رفرش توکن نامعتبر یا منقضی شده است.");
        }

        // Get current user information
        var userResult = await _userIdentityService.GetUserForTokenAsync(
            rotationResult.UserId,
            cancellationToken);

        // Revoke the family if the user is no longer allowed to sign in
        if (!userResult.Succeeded ||
            string.IsNullOrWhiteSpace(userResult.UserId) ||
            string.IsNullOrWhiteSpace(userResult.UserName))
        {
            await _refreshTokenService.RevokeAsync(
                rotationResult.RefreshToken,
                CancellationToken.None);

            throw new UnauthorizedAccessException(
                "حساب کاربری مجاز به تمدید نشست نیست.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Generate new access token using current user information
        var tokenResult = _jwtTokenService.GenerateAccessToken(
            userResult.UserId,
            userResult.UserName,
            userResult.Email,
            userResult.Roles);

        // Return new authentication response
        return new AuthResponseDto
        {
            UserId = userResult.UserId,
            UserName = userResult.UserName,
            Email = userResult.Email ?? string.Empty,
            AccessToken = tokenResult.AccessToken,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            RefreshToken = rotationResult.RefreshToken,
            RefreshTokenExpiresAtUtc = rotationResult.ExpiresAtUtc.Value,
            Roles = userResult.Roles
        };
    }
}
