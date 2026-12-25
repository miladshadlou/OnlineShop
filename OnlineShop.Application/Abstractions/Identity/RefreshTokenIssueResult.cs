namespace OnlineShop.Application.Abstractions.Identity;

public sealed record RefreshTokenIssueResult(
    string RefreshToken,
    DateTime ExpiresAtUtc,
    DateTime FamilyExpiresAtUtc);