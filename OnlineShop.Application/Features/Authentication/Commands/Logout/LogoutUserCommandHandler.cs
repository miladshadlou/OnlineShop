using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.Logout;

public sealed class LogoutUserCommandHandler
    : ICommandHandler<LogoutUserCommand, bool>
{
    private readonly IRefreshTokenService _refreshTokenService;

    public LogoutUserCommandHandler(
        IRefreshTokenService refreshTokenService)
    {
        _refreshTokenService = refreshTokenService;
    }

    public async Task<bool> Handle(
        LogoutUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        cancellationToken.ThrowIfCancellationRequested();

        // Revoke the refresh token family
        var revoked = await _refreshTokenService.RevokeAsync(
            command.RefreshToken,
            cancellationToken);

        return revoked;
    }
}