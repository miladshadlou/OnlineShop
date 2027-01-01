namespace OnlineShop.Domain.Entities;

public class Product
{
    public int Id { get; private set; }

    public int CategoryId { get; private set; }

    public Category Category { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    // Used when the product has no variants
    public decimal Price { get; private set; }

    public int Stock { get; private set; }

    public bool IsActive { get; private set; } = true;

    private readonly List<ProductVariant> _variants = new();

    public IReadOnlyCollection<ProductVariant> Variants =>
        _variants.AsReadOnly();

    // For EF Core
    private Product() { }

    public Product(
        string name,
        string? description,
        decimal price,
        int stock,
        int categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name cannot be empty.");

        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock));

        if (categoryId <= 0)
            throw new ArgumentOutOfRangeException(nameof(categoryId));

        Name = name.Trim();
        Description = description?.Trim();
        Price = price;
        Stock = stock;
        CategoryId = categoryId;
    }

    public void ChangeCategory(int categoryId)
    {
        if (categoryId <= 0)
            throw new ArgumentOutOfRangeException(nameof(categoryId));

        CategoryId = categoryId;
    }

    public ProductVariant AddVariant(
        string name,
        decimal price,
        int stock)
    {
        if (_variants.Any(v =>
            string.Equals(
                v.Name,
                name?.Trim(),
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "A variant with this name already exists.");
        }

        var variant = new ProductVariant(this, name, price, stock);

        _variants.Add(variant);

        return variant;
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
                "Insufficient product stock.");

        Stock -= quantity;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void UpdateDetails(
    string name,
    string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name cannot be empty.");

        Name = name.Trim();
        Description = description?.Trim();
    }

    public void SetStock(int stock)
    {
        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock));

        Stock = stock;
    }
}