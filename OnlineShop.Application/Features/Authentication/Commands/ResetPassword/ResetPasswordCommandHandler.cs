
using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler
    : ICommandHandler<ResetPasswordCommand, IdentityOperationResult>
{
    private readonly IUserIdentityService _userIdentityService;

    public ResetPasswordCommandHandler(
        IUserIdentityService userIdentityService)
    {
        _userIdentityService = userIdentityService;
    }

    public async Task<IdentityOperationResult> Handle(
        ResetPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        cancellationToken.ThrowIfCancellationRequested();

        // Reset user password
        return await _userIdentityService.ResetPasswordAsync(
            command.Email,
            command.Token,
            command.NewPassword,
            cancellationToken);
    }
}
