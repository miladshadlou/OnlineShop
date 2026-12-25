using OnlineShop.Application.Abstractions.Email;
using OnlineShop.Application.Abstractions.Identity;
using OnlineShop.Application.Abstractions.Messaging;

namespace OnlineShop.Application.Features.Authentication.Commands.ForgotPassword;

public sealed class ForgotPasswordCommandHandler
    : ICommandHandler<ForgotPasswordCommand, bool>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly IPasswordResetEmailSender _emailSender;

    public ForgotPasswordCommandHandler(
        IUserIdentityService userIdentityService,
        IPasswordResetEmailSender emailSender)
    {
        _userIdentityService = userIdentityService;
        _emailSender = emailSender;
    }

    public async Task<bool> Handle(
        ForgotPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        cancellationToken.ThrowIfCancellationRequested();

        // Generate password reset token
        var resetToken =
            await _userIdentityService.GeneratePasswordResetTokenAsync(
                command.Email.Trim(),
                cancellationToken);

        // User not found
        // Return the same result to prevent user enumeration
        if (resetToken == null)
        {
            return true;
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Send password reset email
        await _emailSender.SendPasswordResetAsync(
            command.Email.Trim(),
            resetToken,
            cancellationToken);

        return true;
    }
}