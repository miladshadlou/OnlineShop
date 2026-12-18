namespace OnlineShop.Application.Abstractions.Identity;

public sealed record JwtTokenResult(
    string AccessToken,
    DateTime ExpiresAtUtc);