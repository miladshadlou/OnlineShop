using OnlineShop.Domain.Enums;

namespace OnlineShop.Domain.Entities;

public class Order
{
    public int Id { get; private set; }

    public string UserId { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }

    public OrderStatus Status { get; private set; }

    public PaymentStatus PaymentStatus { get; private set; }

    public PaymentMethod PaymentMethod { get; private set; }

    public ShippingMethod ShippingMethod { get; private set; }

    public decimal ShippingCost { get; private set; }

    public DateTime? PaymentUnknownSince { get; private set; }

    // Recipient Snapshot
    public string RecipientName { get; private set; } = string.Empty;

    public string RecipientPhone { get; private set; } = string.Empty;

    public string Province { get; private set; } = string.Empty;

    public string City { get; private set; } = string.Empty;

    public string AddressLine { get; private set; } = string.Empty;

    public string PostalCode { get; private set; } = string.Empty;


    // Order Items
    private readonly List<OrderItem> _items = new();

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();


    // Calculated Properties
    public decimal SubTotal =>
        _items.Sum(item => item.TotalPrice);

    public decimal TotalAmount =>
        SubTotal + ShippingCost;


    // For EF Core
    private Order()
    {
    }


    // Main Constructor
    public Order(
        string userId,
        PaymentMethod paymentMethod,
        ShippingMethod shippingMethod,
        decimal shippingCost,
        string recipientName,
        string recipientPhone,
        string province,
        string city,
        string addressLine,
        string postalCode,
        IEnumerable<OrderItem> items)
    {
        // Validate UserId
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId cannot be empty.");

        // Validate PaymentMethod
        if (!Enum.IsDefined(typeof(PaymentMethod), paymentMethod))
            throw new ArgumentOutOfRangeException(nameof(paymentMethod));

        // Validate ShippingMethod
        if (!Enum.IsDefined(typeof(ShippingMethod), shippingMethod))
            throw new ArgumentOutOfRangeException(nameof(shippingMethod));

        // Validate ShippingCost
        if (shippingCost < 0)
            throw new ArgumentOutOfRangeException(nameof(shippingCost));

        // Validate Recipient Information
        if (string.IsNullOrWhiteSpace(recipientName))
            throw new ArgumentException("RecipientName cannot be empty.");

        if (string.IsNullOrWhiteSpace(recipientPhone))
            throw new ArgumentException("RecipientPhone cannot be empty.");

        if (string.IsNullOrWhiteSpace(province))
            throw new ArgumentException("Province cannot be empty.");

        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("City cannot be empty.");

        if (string.IsNullOrWhiteSpace(addressLine))
            throw new ArgumentException("AddressLine cannot be empty.");

        if (string.IsNullOrWhiteSpace(postalCode))
            throw new ArgumentException("PostalCode cannot be empty.");

        // Validate Order Items
        ArgumentNullException.ThrowIfNull(items);

        var orderItems = items.ToList();

        if (orderItems.Count == 0)
            throw new ArgumentException("An order must contain at least one item.");

        if (orderItems.Any(item => item is null))
            throw new ArgumentException("Order items cannot contain null values.");

        // Check for duplicate product variants
        var hasDuplicateItems = orderItems
            .GroupBy(item => new
            {
                item.ProductId,
                item.ProductVariantId
            })
            .Any(group => group.Count() > 1);

        if (hasDuplicateItems)
            throw new InvalidOperationException(
                "An order cannot contain duplicate product variants.");

        // Assign Properties
        UserId = userId.Trim();

        PaymentMethod = paymentMethod;
        ShippingMethod = shippingMethod;

        ShippingCost = shippingCost;

        RecipientName = recipientName.Trim();
        RecipientPhone = recipientPhone.Trim();

        Province = province.Trim();
        City = city.Trim();

        AddressLine = addressLine.Trim();
        PostalCode = postalCode.Trim();

        CreatedAt = DateTime.UtcNow;


        // Initial Order Status
        Status = paymentMethod switch
        {
            PaymentMethod.Online => OrderStatus.PendingPayment,
            PaymentMethod.CashOnDelivery => OrderStatus.Processing,
            _ => throw new NotSupportedException(
                "This payment method is not supported.")
        };

        PaymentStatus = PaymentStatus.Pending;


        // Add Order Items
        _items.AddRange(orderItems);
    }

    public void MarkPaymentAsPaid()
    {
        if (PaymentStatus == PaymentStatus.Paid)
            throw new InvalidOperationException(
                "Payment has already been completed.");

        if (PaymentStatus == PaymentStatus.Refunded)
            throw new InvalidOperationException(
                "This payment has already been refunded.");

        switch (PaymentMethod)
        {
            case PaymentMethod.Online:

                if (PaymentStatus != PaymentStatus.Pending &&
                    PaymentStatus != PaymentStatus.Unknown)
                    throw new InvalidOperationException(
                        "Payment cannot be marked as paid.");

                if (Status != OrderStatus.PendingPayment &&
                    Status != OrderStatus.Cancelled)
                    throw new InvalidOperationException(
                        "Online payment cannot be completed in the current order status.");

                break;

            case PaymentMethod.CashOnDelivery:

                if (Status != OrderStatus.Shipped)
                    throw new InvalidOperationException(
                        "COD payment can only be completed after shipping.");

                if (PaymentStatus != PaymentStatus.Pending)
                    throw new InvalidOperationException(
                        "Invalid payment status for COD order.");

                break;

            default:
                throw new NotSupportedException(
                    "This payment method is not supported.");
        }

        PaymentStatus = PaymentStatus.Paid;

        // Move to processing only if the order is waiting for payment.
        // A cancelled order must remain cancelled.
        if (Status == OrderStatus.PendingPayment)
            Status = OrderStatus.Processing;

        PaymentUnknownSince = null;
    }

    public void MarkPaymentAsFailed()
    {
        if (PaymentMethod != PaymentMethod.Online)
            throw new InvalidOperationException("Failed payment is only applicable to online payments.");

        if (PaymentStatus != PaymentStatus.Pending &&
            PaymentStatus != PaymentStatus.Unknown)
            throw new InvalidOperationException("Payment cannot be marked as failed.");

        PaymentStatus = PaymentStatus.Failed;

        PaymentUnknownSince = null;
    }

    public void MarkPaymentAsUnknown()
    {
        if (PaymentMethod != PaymentMethod.Online)
            throw new InvalidOperationException("Unknown payment status is only applicable to online payments.");

        if (PaymentStatus != PaymentStatus.Pending)
            throw new InvalidOperationException("Payment status cannot be changed to unknown.");

        PaymentStatus = PaymentStatus.Unknown;
        PaymentUnknownSince = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new InvalidOperationException("Order has already been cancelled.");

        if (Status == OrderStatus.Shipped)
            throw new InvalidOperationException("A shipped order cannot be cancelled.");

        if (Status == OrderStatus.Delivered)
            throw new InvalidOperationException("A delivered order cannot be cancelled.");

        if (PaymentStatus == PaymentStatus.Unknown)
        {
            if (PaymentUnknownSince == null ||
                DateTime.UtcNow < PaymentUnknownSince.Value.AddHours(4))
            {
                throw new InvalidOperationException(
                    "Order cannot be cancelled yet because payment is unknown.");
            }
        }

        Status = OrderStatus.Cancelled;
    }

    public void MarkPaymentAsRefunded()
    {
        if (Status != OrderStatus.Cancelled)
            throw new InvalidOperationException(
                "Only cancelled orders can be refunded.");

        if (PaymentStatus == PaymentStatus.Refunded)
            throw new InvalidOperationException(
                "Payment has already been refunded.");

        if (PaymentStatus != PaymentStatus.Paid)
            throw new InvalidOperationException(
                "Only paid orders can be refunded.");

        PaymentStatus = PaymentStatus.Refunded;
    }

    public void MarkAsShipped()
    {
        if (Status != OrderStatus.Processing)
            throw new InvalidOperationException(
                "Only processing orders can be shipped.");

        switch (PaymentMethod)
        {
            case PaymentMethod.Online:

                if (PaymentStatus != PaymentStatus.Paid)
                    throw new InvalidOperationException(
                        "Online payment must be completed before shipping.");

                break;

            case PaymentMethod.CashOnDelivery:

                if (PaymentStatus != PaymentStatus.Pending)
                    throw new InvalidOperationException(
                        "Invalid payment status for COD order.");

                break;

            default:
                throw new NotSupportedException(
                    "This payment method is not supported.");
        }

        Status = OrderStatus.Shipped;
    }

    public void MarkAsDelivered()
    {
        if (Status != OrderStatus.Shipped)
            throw new InvalidOperationException(
                "Only shipped orders can be delivered.");

        switch (PaymentMethod)
        {
            case PaymentMethod.Online:

                if (PaymentStatus != PaymentStatus.Paid)
                    throw new InvalidOperationException(
                        "Online payment must be completed before delivery.");

                break;

            case PaymentMethod.CashOnDelivery:

                if (PaymentStatus != PaymentStatus.Paid)
                    throw new InvalidOperationException(
                        "COD payment must be completed before delivery.");

                break;

            default:
                throw new NotSupportedException(
                    "This payment method is not supported.");
        }

        Status = OrderStatus.Delivered;
    }

    public void RetryPayment()
    {
        if (PaymentMethod != PaymentMethod.Online)
            throw new InvalidOperationException(
                "Retry payment is only applicable to online payments.");

        if (Status == OrderStatus.Cancelled)
            throw new InvalidOperationException(
                "Cancelled orders cannot retry payment.");

        if (PaymentStatus != PaymentStatus.Failed)
            throw new InvalidOperationException(
                "Only failed payments can be retried.");

        PaymentStatus = PaymentStatus.Pending;
        Status = OrderStatus.PendingPayment;
        PaymentUnknownSince = null;
    }
}