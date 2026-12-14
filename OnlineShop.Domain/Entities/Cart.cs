namespace OnlineShop.Domain.Entities;

public class Cart
{
    public int Id { get; private set; }
    public string? UserId { get; private set; }
    public string? SessionId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    private readonly List<CartItem> _items = new();
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();
    public decimal TotalPrice => _items.Sum(item => item.TotalPrice);
    public int TotalQuantity => _items.Sum(item => item.Quantity);

    public Cart(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException(
                "UserId cannot be empty.",
                nameof(userId));

        UserId = userId.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    private Cart() { }
    public static Cart CreateGuestCart(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ArgumentException(
                "SessionId cannot be empty.",
                nameof(sessionId));

        return new Cart
        {
            SessionId = sessionId.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }
    public void AddItem(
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

        var existingItem = _items.FirstOrDefault(
            item => item.ProductId == productId &&
            item.ProductVariantId == productVariantId);

        if (existingItem != null)
        {
            existingItem.IncreaseQuantity(quantity);
            existingItem.UpdateUnitPrice(unitPrice);
            return;
        }

        var newItem = new CartItem(
        productId,
        productVariantId,
        quantity,
        unitPrice);

        _items.Add(newItem);
    }

    public void UpdateItemPrice(
    int productId,
    int? productVariantId,
    decimal newUnitPrice)
    {
        if (productId <= 0)
            throw new ArgumentOutOfRangeException(nameof(productId));

        if (productVariantId.HasValue && productVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(productVariantId));

        if (newUnitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(newUnitPrice));

        var existingItem = _items.FirstOrDefault(
            item => item.ProductId == productId &&
                    item.ProductVariantId == productVariantId);

        if (existingItem == null)
            throw new InvalidOperationException(
                "Product not found in cart.");

        existingItem.UpdateUnitPrice(newUnitPrice);
    }
    public void DecreaseItemQuantity(
    int productId,
    int? productVariantId,
    int amount = 1)
    {
        if (productId <= 0)
            throw new ArgumentOutOfRangeException(nameof(productId));

        if (productVariantId.HasValue && productVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(productVariantId));

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount));

        var existingItem = _items.FirstOrDefault(
            item => item.ProductId == productId &&
            item.ProductVariantId == productVariantId);

        if (existingItem == null)
            throw new InvalidOperationException(
                "Product not found in cart.");

        if (amount > existingItem.Quantity)
            throw new InvalidOperationException(
                "Cannot decrease quantity by more than the current quantity.");

        if (amount == existingItem.Quantity)
        {
            _items.Remove(existingItem);
            return;
        }

        existingItem.DecreaseQuantity(amount);
    }

    public void RemoveItem(int productId, int? productVariantId)
    {
        if (productId <= 0)
            throw new ArgumentOutOfRangeException(nameof(productId));

        if (productVariantId.HasValue && productVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(productVariantId));

        var existingItem = _items.FirstOrDefault(
            item => item.ProductId == productId &&
            item.ProductVariantId == productVariantId);

        if (existingItem == null)
            throw new InvalidOperationException(
                "Product not found in cart.");

        _items.Remove(existingItem);
    }

    public void ClearCart()
    {
        _items.Clear();
    }

    public void AssignToUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException(
                "UserId cannot be empty.",
                nameof(userId));

        if (UserId != null || string.IsNullOrWhiteSpace(SessionId))
            throw new InvalidOperationException(
                "Only guest carts can be assigned to a user.");

        UserId = userId.Trim();
        SessionId = null;
    }
}
