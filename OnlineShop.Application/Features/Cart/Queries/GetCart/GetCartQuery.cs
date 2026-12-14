namespace OnlineShop.Application.Features.Cart.Queries.GetCart;

public record GetCartQuery(
    string? UserId,
    string? SessionId);