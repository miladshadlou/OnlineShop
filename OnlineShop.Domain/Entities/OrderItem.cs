namespace OnlineShop.Domain.Entities;

public class OrderItem
{
    public int Id { get; private set; }

    public int OrderId { get; private set; }

    public int ProductId { get; private set; }

    public int? ProductVariantId { get; private set; }

    // Product Snapshot
    public string ProductName { get; private set; } = string.Empty;

    // Product Variant Snapshot
    public string? VariantName { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal TotalPrice => Quantity * UnitPrice;


    // For EF Core
    private OrderItem()
    {
    }


    public OrderItem(
        int productId,
        int? productVariantId,
        string productName,
        string? variantName,
        int quantity,
        decimal unitPrice)
    {
        if (productId <= 0)
            throw new ArgumentException("ProductId must be greater than zero.");

        if (productVariantId.HasValue && productVariantId.Value <= 0)
            throw new ArgumentException("ProductVariantId must be greater than zero.");

        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("ProductName cannot be empty.");

        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.");

        if (unitPrice < 0)
            throw new ArgumentException("UnitPrice cannot be negative.");

        if (productVariantId.HasValue && string.IsNullOrWhiteSpace(variantName))
            throw new ArgumentException("VariantName is required when ProductVariantId exists.");

        if (!productVariantId.HasValue && !string.IsNullOrWhiteSpace(variantName))
            throw new ArgumentException("VariantName cannot exist without ProductVariantId.");


        ProductId = productId;
        ProductVariantId = productVariantId;

        ProductName = productName.Trim();
        VariantName = string.IsNullOrWhiteSpace(variantName)
            ? null
            : variantName.Trim();

        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}