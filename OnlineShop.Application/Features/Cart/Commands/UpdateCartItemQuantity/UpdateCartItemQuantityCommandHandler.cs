
using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;

using CartEntity = OnlineShop.Domain.Entities.Cart;

namespace OnlineShop.Application.Features.Cart.Commands.UpdateCartItemQuantity;

public class UpdateCartItemQuantityCommandHandler
    : ICommandHandler<UpdateCartItemQuantityCommand>
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCartItemQuantityCommandHandler(
        ICartRepository cartRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        UpdateCartItemQuantityCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ProductId <= 0)
            throw new ArgumentOutOfRangeException(nameof(command.ProductId));

        if (command.ProductVariantId.HasValue &&
            command.ProductVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.ProductVariantId));

        if (command.Quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(command.Quantity));

        if (string.IsNullOrWhiteSpace(command.UserId) &&
            string.IsNullOrWhiteSpace(command.SessionId))
            throw new ArgumentException(
                "UserId or SessionId must be provided.");

        // Get cart
        CartEntity? cart;

        if (!string.IsNullOrWhiteSpace(command.UserId))
        {
            cart = await _cartRepository.GetByUserIdAsync(
                command.UserId,
                cancellationToken);
        }
        else
        {
            cart = await _cartRepository.GetBySessionIdAsync(
                command.SessionId!,
                cancellationToken);
        }

        if (cart == null)
            throw new InvalidOperationException("Cart not found.");

        // Find cart item
        var existingItem = cart.Items.FirstOrDefault(item =>
            item.ProductId == command.ProductId &&
            item.ProductVariantId == command.ProductVariantId);

        if (existingItem == null)
            throw new InvalidOperationException(
                "Product not found in cart.");

        // Get current product information
        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null || !product.IsActive)
            throw new InvalidOperationException(
                "Product is not available.");

        decimal unitPrice;
        int availableStock;

        if (product.Variants.Count > 0)
        {
            if (!command.ProductVariantId.HasValue)
                throw new InvalidOperationException(
                    "A product variant must be selected.");

            var variant = product.Variants.FirstOrDefault(
                v => v.Id == command.ProductVariantId.Value);

            if (variant == null || !variant.IsActive)
                throw new InvalidOperationException(
                    "Product variant is not available.");

            unitPrice = variant.Price;
            availableStock = variant.Stock;
        }
        else
        {
            if (command.ProductVariantId.HasValue)
                throw new InvalidOperationException(
                    "This product does not have variants.");

            unitPrice = product.Price;
            availableStock = product.Stock;
        }

        // Check stock
        if (command.Quantity > availableStock)
            throw new InvalidOperationException(
                "Insufficient product stock.");

        // Update quantity and price
        if (command.Quantity > existingItem.Quantity)
        {
            var additionalQuantity =
                command.Quantity - existingItem.Quantity;

            cart.AddItem(
                command.ProductId,
                command.ProductVariantId,
                additionalQuantity,
                unitPrice);
        }
        else
        {
            if (command.Quantity < existingItem.Quantity)
            {
                var decreaseAmount =
                    existingItem.Quantity - command.Quantity;

                cart.DecreaseItemQuantity(
                    command.ProductId,
                    command.ProductVariantId,
                    decreaseAmount);
            }

            cart.UpdateItemPrice(
                command.ProductId,
                command.ProductVariantId,
                unitPrice);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
