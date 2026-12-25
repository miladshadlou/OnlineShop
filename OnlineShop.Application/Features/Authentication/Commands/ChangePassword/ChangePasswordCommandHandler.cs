using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.ChangePassword;

public sealed class ChangePasswordCommandHandler
    : ICommandHandler<ChangePasswordCommand, IdentityOperationResult>
{
    private readonly IUserPasswordManagementService
        _passwordManagementService;

    public ChangePasswordCommandHandler(
        IUserPasswordManagementService passwordManagementService)
    {
        _passwordManagementService = passwordManagementService;
    }

    public async Task<IdentityOperationResult> Handle(
        ChangePasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await _passwordManagementService
            .ChangePasswordAndRevokeSessionsAsync(
                command.UserId,
                command.CurrentPassword,
                command.NewPassword,
                cancellationToken);
    }
}