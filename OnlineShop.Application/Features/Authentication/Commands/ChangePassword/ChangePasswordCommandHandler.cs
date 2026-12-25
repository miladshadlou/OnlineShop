using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.ChangePassword;

public sealed class ChangePasswordCommandHandler
    : ICommandHandler<ChangePasswordCommand, IdentityOperationResult>
{
    private readonly IUserIdentityService _userIdentityService;

    public ChangePasswordCommandHandler(
        IUserIdentityService userIdentityService)
    {
        _userIdentityService = userIdentityService;
    }

    public async Task<IdentityOperationResult> Handle(
        ChangePasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Change user password
        return await _userIdentityService.ChangePasswordAsync(
            command.UserId,
            command.CurrentPassword,
            command.NewPassword,
            cancellationToken);
    }
}