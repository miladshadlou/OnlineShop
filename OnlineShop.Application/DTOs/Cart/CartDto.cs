namespace OnlineShop.Application.DTOs.Cart;

public class CartDto
{

    public IReadOnlyCollection<CartItemDto> Items { get; set; }
        = Array.Empty<CartItemDto>();

    public int TotalQuantity { get; set; }

    public decimal TotalPrice { get; set; }
}