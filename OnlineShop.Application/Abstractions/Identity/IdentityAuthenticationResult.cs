namespace OnlineShop.Application.Abstractions.Identity;

public sealed record IdentityAuthenticationResult(
    bool Succeeded,
    bool IsLockedOut,
    bool IsNotAllowed,
    string? UserId,
    string? UserName,
    string? Email,
    IReadOnlyCollection<string> Roles,
    string? SecurityStamp = null);