using OnlineShop.Domain.Entities;
using Xunit;

namespace OnlineShop.Domain.Tests.Entities;

public class CartTests
{
    [Fact]
    public void AddItem_WhenSameProductAndVariantAddedAgain_IncreasesQuantityAndUpdatesPrice()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 1,
            unitPrice: 100000m
        );

        // Act
        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 2,
            unitPrice: 120000m
        );

        // Assert
        var cartItem = Assert.Single(cart.Items);

        Assert.Equal(3, cartItem.Quantity);

        Assert.Equal(120000m, cartItem.UnitPrice);

        Assert.Equal(360000m, cartItem.TotalPrice);

        Assert.Equal(3, cart.TotalQuantity);

        Assert.Equal(360000m, cart.TotalPrice);
    }

    [Fact]
    public void AddItem_WithDifferentVariants_CreatesSeparateItems()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 1,
            unitPrice: 100000m
        );
        // Arrange

        cart.AddItem(
            productId: 10,
            productVariantId: 3,
            quantity: 2,
            unitPrice: 120000m
        );

        // Assert
        // Assert
        Assert.Equal(2, cart.Items.Count);

        Assert.Equal(3, cart.TotalQuantity);

        var variant2 = cart.Items.Single(
            item => item.ProductVariantId == 2);

        var variant3 = cart.Items.Single(
            item => item.ProductVariantId == 3);

        Assert.Equal(1, variant2.Quantity);

        Assert.Equal(2, variant3.Quantity);

        Assert.Equal(100000m, variant2.UnitPrice);

        Assert.Equal(120000m, variant3.UnitPrice);

        Assert.Equal(340000m, cart.TotalPrice);

    }

    [Fact]
    public void DecreaseItemQuantity_WithValidAmount_DecreasesQuantity()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 3,
            unitPrice: 100000m
        );

        // Act
        cart.DecreaseItemQuantity(
            productId: 10,
            productVariantId: 2,
            amount: 1
        );

        // Assert
        var cartItem = Assert.Single(cart.Items);

        Assert.Equal(2, cartItem.Quantity);

        Assert.Equal(2, cart.TotalQuantity);

        Assert.Equal(100000m, cartItem.UnitPrice);

        Assert.Equal(200000m, cartItem.TotalPrice);

        Assert.Equal(200000m, cart.TotalPrice);
    }

    [Fact]
    public void DecreaseItemQuantity_WhenAmountEqualsCurrentQuantity_RemovesItem()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 2,
            unitPrice: 100000m
        );

        // Act
        cart.DecreaseItemQuantity(
            productId: 10,
            productVariantId: 2,
            amount: 2
        );

        // Assert
        Assert.Empty(cart.Items);

        Assert.Equal(0, cart.TotalQuantity);

        Assert.Equal(0m, cart.TotalPrice);
    }

    [Fact]
    public void DecreaseItemQuantity_WhenAmountExceedsCurrentQuantity_ThrowsException()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 3,
            unitPrice: 100000m
        );

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
        {
            cart.DecreaseItemQuantity(
                productId: 10,
                productVariantId: 2,
                amount: 5
            );
        });

        // Verify that quantity remains unchanged
        Assert.Equal(3, Assert.Single(cart.Items).Quantity);
    }
    [Fact]
    public void RemoveItem_WithExistingProduct_RemovesOnlySpecifiedItem()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(10, 2, 2, 100000m);
        cart.AddItem(10, 3, 1, 150000m);

        // Act
        cart.RemoveItem(10, 2);

        // Assert
        var remainingItem = Assert.Single(cart.Items);

        Assert.Equal(3, remainingItem.ProductVariantId);
        Assert.Equal(1, remainingItem.Quantity);

        Assert.Equal(1, cart.TotalQuantity);
        Assert.Equal(150000m, cart.TotalPrice);
    }

    [Fact]
    public void UpdateItemPrice_WithExistingProduct_UpdatesUnitPrice()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 2,
            unitPrice: 100000m
        );

        // Act
        cart.UpdateItemPrice(
            productId: 10,
            productVariantId: 2,
            newUnitPrice: 150000m
        );

        // Assert
        var cartItem = Assert.Single(cart.Items);

        Assert.Equal(2, cartItem.Quantity);
        Assert.Equal(150000m, cartItem.UnitPrice);
        Assert.Equal(300000m, cartItem.TotalPrice);
        Assert.Equal(300000m, cart.TotalPrice);
    }
    [Fact]
    public void UpdateItemPrice_WithNonExistingProduct_ThrowsException()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(
            productId: 10,
            productVariantId: 2,
            quantity: 2,
            unitPrice: 100000m
        );

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
        {
            cart.UpdateItemPrice(
                productId: 20,
                productVariantId: null,
                newUnitPrice: 150000m
            );
        });

        // Assert - Original item remains unchanged
        var cartItem = Assert.Single(cart.Items);

        Assert.Equal(10, cartItem.ProductId);
        Assert.Equal(2, cartItem.Quantity);
        Assert.Equal(100000m, cartItem.UnitPrice);
        Assert.Equal(200000m, cart.TotalPrice);
    }
    [Fact]
    public void ClearCart_WhenCartContainsItems_RemovesAllItems()
    {
        // Arrange
        var cart = new Cart("user-123");

        cart.AddItem(10, 2, 2, 100000m);
        cart.AddItem(20, 3, 1, 150000m);

        // Act
        cart.ClearCart();

        // Assert
        Assert.Empty(cart.Items);

        Assert.Equal(0, cart.TotalQuantity);

        Assert.Equal(0m, cart.TotalPrice);
    }
}