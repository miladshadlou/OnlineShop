using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.Register;

public sealed class RegisterUserCommandHandler
    : ICommandHandler<RegisterUserCommand, IdentityOperationResult>
{
    private readonly IUserIdentityService _userIdentityService;

    public RegisterUserCommandHandler(
        IUserIdentityService userIdentityService)
    {
        _userIdentityService = userIdentityService;
    }

    public Task<IdentityOperationResult> Handle(
        RegisterUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        return _userIdentityService.CreateUserAsync(
            command.UserName,
            command.Email,
            command.Password,
            cancellationToken);
    }
}