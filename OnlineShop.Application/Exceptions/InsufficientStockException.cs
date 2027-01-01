namespace OnlineShop.Application.Exceptions;

public sealed class InsufficientStockException : Exception
{
    public InsufficientStockException()
        : base("Insufficient product stock.")
    {
    }
}