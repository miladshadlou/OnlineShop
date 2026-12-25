namespace OnlineShop.Application.Features.Authentication.Commands.Refresh;

public sealed record RefreshUserCommand(
    string RefreshToken);