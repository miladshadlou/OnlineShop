namespace OnlineShop.Application.Features.Authentication.Commands.Register;

public sealed record RegisterUserCommand(
    string UserName,
    string Email,
    string Password);