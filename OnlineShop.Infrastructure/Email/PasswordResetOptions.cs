namespace OnlineShop.Infrastructure.Email;

public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public string ResetPasswordUrl { get; set; } = string.Empty;
}