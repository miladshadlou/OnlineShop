namespace OnlineShop.Application.Abstractions.Identity;

public sealed record IdentityOperationResult(
    bool Succeeded,
    string? UserId,
    IReadOnlyCollection<string> Errors);