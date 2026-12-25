namespace OnlineShop.Infrastructure.Identity;

public sealed class RefreshTokenOptions
{
    public const string SectionName = "RefreshToken";

    public int IdleLifetimeDays { get; set; } = 7;

    public int AbsoluteLifetimeDays { get; set; } = 30;
}