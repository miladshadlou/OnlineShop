namespace OnlineShop.Application.Features.Cart.Commands.ClearCart;

public record ClearCartCommand(
    string? UserId,
    string? SessionId);