using OnlineShop.Domain.Entities;
using Xunit;

namespace OnlineShop.Domain.Tests.Entities;

public class CartItemTests
{
    [Fact]
    public void TotalPrice_WithValidValues_ReturnsCorrectAmount()
    {
        // Arrange
        var item = new CartItem(
            productId: 10,
            productVariantId: 2,
            quantity: 3,
            unitPrice: 100000m
        );

        // Act
        var result = item.TotalPrice;

        // Assert
        Assert.Equal(300000m, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Constructor_WithInvalidProductId_ThrowsException(int productId)
    {
        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            var item = new CartItem(
                productId: productId,
                productVariantId: null,
                quantity: 1,
                unitPrice: 100000m
            );
        });
    }
}