namespace OnlineShop.Application.Features.Cart.Commands.MergeGuestCart;

public record MergeGuestCartCommand(
    string UserId,
    string SessionId);