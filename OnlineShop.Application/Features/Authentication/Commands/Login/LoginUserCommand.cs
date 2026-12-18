namespace OnlineShop.Application.Features.Authentication.Commands.Login;

public sealed record LoginUserCommand(
    string Identifier,
    string Password);