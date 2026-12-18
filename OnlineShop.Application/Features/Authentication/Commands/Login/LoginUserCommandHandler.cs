
using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Commands.Login;

public sealed class LoginUserCommandHandler
    : ICommandHandler<LoginUserCommand, AuthResponseDto>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly IJwtTokenService _jwtTokenService;

    public LoginUserCommandHandler(
        IUserIdentityService userIdentityService,
        IJwtTokenService jwtTokenService)
    {
        _userIdentityService = userIdentityService;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponseDto> Handle(
        LoginUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Authenticate user
        var authResult = await _userIdentityService.AuthenticateAsync(
            command.Identifier,
            command.Password,
            cancellationToken);

        // Authentication failed
        if (!authResult.Succeeded)
        {
            throw new UnauthorizedAccessException(
                "نام کاربری یا ایمیل یا رمز عبور صحیح نیست.");
        }

        // Validate authentication result
        if (string.IsNullOrWhiteSpace(authResult.UserId) ||
            string.IsNullOrWhiteSpace(authResult.UserName))
        {
            throw new InvalidOperationException(
                "Authentication result contains invalid user information.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Generate JWT
        var tokenResult = _jwtTokenService.GenerateAccessToken(
            authResult.UserId,
            authResult.UserName,
            authResult.Email,
            authResult.Roles);

        // Create response
        return new AuthResponseDto
        {
            UserId = authResult.UserId,
            UserName = authResult.UserName,
            Email = authResult.Email ?? string.Empty,
            AccessToken = tokenResult.AccessToken,
            ExpiresAtUtc = tokenResult.ExpiresAtUtc,
            Roles = authResult.Roles
        };
    }
}
