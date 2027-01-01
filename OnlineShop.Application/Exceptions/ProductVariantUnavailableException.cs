namespace OnlineShop.Application.Exceptions;

public sealed class ProductVariantUnavailableException : Exception
{
    public ProductVariantUnavailableException()
        : base("Product variant is not available.")
    {
    }
}