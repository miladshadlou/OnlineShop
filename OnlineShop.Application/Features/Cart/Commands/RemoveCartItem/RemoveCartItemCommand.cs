namespace OnlineShop.Application.Features.Cart.Commands.RemoveCartItem;

public record RemoveCartItemCommand(
    string? UserId,
    string? SessionId,
    int ProductId,
    int? ProductVariantId);