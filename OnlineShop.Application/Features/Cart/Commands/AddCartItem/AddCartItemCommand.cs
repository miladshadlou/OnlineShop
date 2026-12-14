namespace OnlineShop.Application.Features.Cart.Commands.AddCartItem;

public record AddCartItemCommand(
    string? UserId,
    string? SessionId,
    int ProductId,
    int? ProductVariantId,
    int Quantity);