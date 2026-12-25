using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.ResetPassword;

public sealed class ResetPasswordCommandHandler
    : ICommandHandler<ResetPasswordCommand, IdentityOperationResult>
{
    private readonly IUserPasswordManagementService
        _passwordManagementService;

    public ResetPasswordCommandHandler(
        IUserPasswordManagementService passwordManagementService)
    {
        _passwordManagementService = passwordManagementService;
    }

    public async Task<IdentityOperationResult> Handle(
        ResetPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        return await _passwordManagementService
            .ResetPasswordAndRevokeSessionsAsync(
                command.Email,
                command.Token,
                command.NewPassword,
                cancellationToken);
    }
}