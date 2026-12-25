using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using OnlineShop.Application.Abstractions.Email;
using System.Text.Encodings.Web;

namespace OnlineShop.Infrastructure.Email;

public sealed class PasswordResetEmailSender : IPasswordResetEmailSender
{
    private readonly SmtpOptions _smtpOptions;
    private readonly PasswordResetOptions _passwordResetOptions;

    public PasswordResetEmailSender(
        IOptions<SmtpOptions> smtpOptions,
        IOptions<PasswordResetOptions> passwordResetOptions)
    {
        _smtpOptions = smtpOptions.Value;
        _passwordResetOptions = passwordResetOptions.Value;
    }

    public async Task SendPasswordResetAsync(
        string email,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(resetToken);

        cancellationToken.ThrowIfCancellationRequested();

        // Build password reset link
        var resetLink = BuildResetLink(email, resetToken);

        // Create email message
        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _smtpOptions.SenderName,
            _smtpOptions.SenderEmail));

        message.To.Add(MailboxAddress.Parse(email));

        message.Subject = "بازنشانی رمز عبور - OnlineShop";

        // Encode link for safe HTML usage
        var encodedResetLink = HtmlEncoder.Default.Encode(resetLink);

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = $"""
                <!DOCTYPE html>
                <html lang="fa" dir="rtl">
                <head>
                    <meta charset="UTF-8">
                </head>
                <body>
                    <h2>بازنشانی رمز عبور</h2>

                    <p>
                        درخواستی برای بازنشانی رمز عبور حساب OnlineShop
                        شما ثبت شده است.
                    </p>

                    <p>
                        برای تعیین رمز عبور جدید روی لینک زیر کلیک کنید:
                    </p>

                    <a href="{encodedResetLink}">
                        بازنشانی رمز عبور
                    </a>

                    <p>
                        اگر شما چنین درخواستی ثبت نکرده‌اید،
                        این ایمیل را نادیده بگیرید.
                    </p>

                    <p>
                        تیم OnlineShop
                    </p>
                </body>
                </html>
                """,

            TextBody = $"""
                بازنشانی رمز عبور OnlineShop

                برای تعیین رمز عبور جدید از لینک زیر استفاده کنید:

                {resetLink}

                اگر شما چنین درخواستی ثبت نکرده‌اید،
                این ایمیل را نادیده بگیرید.
                """
        };

        message.Body = bodyBuilder.ToMessageBody();

        // Configure secure SMTP connection
        var secureSocketOptions = _smtpOptions.SecurityMode switch
        {
            SmtpSecurityMode.StartTls => SecureSocketOptions.StartTls,

            SmtpSecurityMode.SslOnConnect => SecureSocketOptions.SslOnConnect,

            _ => throw new InvalidOperationException(
                "Unsupported SMTP security mode.")
        };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            _smtpOptions.Host,
            _smtpOptions.Port,
            secureSocketOptions,
            cancellationToken);

        // Authenticate when SMTP credentials are configured
        var hasUserName =
            !string.IsNullOrWhiteSpace(_smtpOptions.UserName);

        var hasPassword =
            !string.IsNullOrWhiteSpace(_smtpOptions.Password);

        if (hasUserName != hasPassword)
        {
            throw new InvalidOperationException(
                "Both SMTP username and password must be configured.");
        }

        if (hasUserName)
        {
            await client.AuthenticateAsync(
                _smtpOptions.UserName,
                _smtpOptions.Password,
                cancellationToken);
        }

        // Send email
        await client.SendAsync(
            message,
            cancellationToken);

        await client.DisconnectAsync(
            quit: true,
            cancellationToken);
    }

    private string BuildResetLink(
        string email,
        string resetToken)
    {
        if (!Uri.TryCreate(
                _passwordResetOptions.ResetPasswordUrl,
                UriKind.Absolute,
                out var resetUri))
        {
            throw new InvalidOperationException(
                "Password reset URL must be a valid absolute URL.");
        }

        // Require HTTPS except for local development URLs
        if (resetUri.Scheme != Uri.UriSchemeHttps &&
            !(resetUri.Scheme == Uri.UriSchemeHttp &&
              resetUri.IsLoopback))
        {
            throw new InvalidOperationException(
                "Password reset URL must use HTTPS.");
        }

        var builder = new UriBuilder(resetUri);

        var existingQuery = resetUri.Query.TrimStart('?');

        var resetParameters =
            $"email={Uri.EscapeDataString(email)}" +
            $"&token={Uri.EscapeDataString(resetToken)}";

        builder.Query = string.IsNullOrEmpty(existingQuery)
            ? resetParameters
            : $"{existingQuery}&{resetParameters}";

        return builder.Uri.AbsoluteUri;
    }
}
