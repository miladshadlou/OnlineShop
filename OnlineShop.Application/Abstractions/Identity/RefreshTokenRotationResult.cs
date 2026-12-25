namespace OnlineShop.Application.Abstractions.Identity;

public sealed record RefreshTokenRotationResult(
    bool Succeeded,
    string? UserId,
    string? RefreshToken,
    DateTime? ExpiresAtUtc,
    RefreshTokenFailureReason FailureReason);