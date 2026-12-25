namespace OnlineShop.Infrastructure.Email;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string SenderName { get; set; } = string.Empty;

    public string SenderEmail { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public SmtpSecurityMode SecurityMode { get; set; }
        = SmtpSecurityMode.StartTls;
}

public enum SmtpSecurityMode
{
    StartTls,
    SslOnConnect
}