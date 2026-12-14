namespace OnlineShop.Application.DTOs.Cart;

public class CartItemDto
{
    public int ProductId { get; set; }

    public int? ProductVariantId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalPrice { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? VariantName { get; set; }

    public bool IsAvailable { get; set; }
}
