namespace OnlineShop.Application.Features.Cart.Commands.UpdateCartItemQuantity;

public record UpdateCartItemQuantityCommand(
    string? UserId,
    string? SessionId,
    int ProductId,
    int? ProductVariantId,
    int Quantity);