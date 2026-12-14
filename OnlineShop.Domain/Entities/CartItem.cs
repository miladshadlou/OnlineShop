namespace OnlineShop.Domain.Entities;

public class CartItem
{
    public int Id { get; private set; }

    public int CartId { get; private set; }

    public int ProductId { get; private set; }

    public int? ProductVariantId { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal TotalPrice => Quantity * UnitPrice;

    private CartItem()
    {
    }

    public CartItem(
    int productId,
    int? productVariantId,
    int quantity,
    decimal unitPrice)
    {
        if (productId <= 0)
            throw new ArgumentOutOfRangeException(nameof(productId));

        if (productVariantId.HasValue && productVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(productVariantId));

        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice));

        ProductId = productId;
        ProductVariantId = productVariantId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
    internal void IncreaseQuantity(int amount = 1)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        Quantity = checked(Quantity + amount);
    }
    internal void DecreaseQuantity(int amount = 1)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        if (amount >= Quantity)
            throw new InvalidOperationException(
                "Quantity cannot be reduced to zero or less.");

        Quantity -= amount;
    }

    internal void UpdateUnitPrice(decimal newUnitPrice)
    {
        if (newUnitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(newUnitPrice));

        UnitPrice = newUnitPrice;
    }
}
