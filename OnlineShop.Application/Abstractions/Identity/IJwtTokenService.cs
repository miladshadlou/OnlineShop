namespace OnlineShop.Application.Abstractions.Identity;

public interface IJwtTokenService
{
    JwtTokenResult GenerateAccessToken(
        string userId,
        string userName,
        string? email,
        IReadOnlyCollection<string> roles);
}