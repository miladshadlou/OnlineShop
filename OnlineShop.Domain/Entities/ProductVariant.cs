
namespace OnlineShop.Domain.Entities;

public class ProductVariant
{
    public int Id { get; private set; }

    public int ProductId { get; private set; }

    public Product Product { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public int Stock { get; private set; }

    public bool IsActive { get; private set; } = true;

    // For EF Core
    private ProductVariant() { }

    internal ProductVariant(
        Product product,
        string name,
        decimal price,
        int stock)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Variant name cannot be empty.");

        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock));

        Product = product;
        Name = name.Trim();
        Price = price;
        Stock = stock;
    }

    public void UpdatePrice(decimal price)
    {
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        Price = price;
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        Stock += quantity;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        if (quantity > Stock)
            throw new InvalidOperationException(
                "Insufficient variant stock.");

        Stock -= quantity;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void UpdateDetails(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Variant name cannot be empty.");

        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        Name = name.Trim();
        Price = price;
    }

    public void SetStock(int stock)
    {
        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock));

        Stock = stock;
    }
}
