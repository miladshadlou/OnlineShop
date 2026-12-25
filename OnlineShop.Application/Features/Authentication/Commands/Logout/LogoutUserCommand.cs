namespace OnlineShop.Application.Features.Authentication.Commands.Logout;

public sealed record LogoutUserCommand(
    string RefreshToken);