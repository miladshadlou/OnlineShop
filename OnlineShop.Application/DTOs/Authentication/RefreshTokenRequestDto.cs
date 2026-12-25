namespace OnlineShop.Application.DTOs.Authentication;

public sealed class RefreshTokenRequestDto
{
    public string RefreshToken { get; set; } = string.Empty;
}