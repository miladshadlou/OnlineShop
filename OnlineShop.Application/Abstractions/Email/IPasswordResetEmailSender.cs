namespace OnlineShop.Application.Abstractions.Email;

public interface IPasswordResetEmailSender
{
    Task SendPasswordResetAsync(
        string email,
        string resetToken,
        CancellationToken cancellationToken = default);
}