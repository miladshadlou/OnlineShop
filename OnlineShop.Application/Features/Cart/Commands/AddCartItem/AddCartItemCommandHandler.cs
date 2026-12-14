
using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;

using CartEntity = OnlineShop.Domain.Entities.Cart;

namespace OnlineShop.Application.Features.Cart.Commands.AddCartItem;

public class AddCartItemCommandHandler
    : ICommandHandler<AddCartItemCommand>
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddCartItemCommandHandler(
        ICartRepository cartRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        AddCartItemCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ProductId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.ProductId));

        if (command.ProductVariantId.HasValue &&
            command.ProductVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.ProductVariantId));

        if (command.Quantity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.Quantity));

        if (string.IsNullOrWhiteSpace(command.UserId) &&
            string.IsNullOrWhiteSpace(command.SessionId))
            throw new ArgumentException(
                "UserId or SessionId must be provided.");

        // Get product
        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null || !product.IsActive)
            throw new InvalidOperationException(
                "Product is not available.");

        decimal unitPrice;
        int availableStock;

        // Check product variant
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

        // Find user's or guest's cart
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

        bool isNewCart = cart == null;

        cart ??= !string.IsNullOrWhiteSpace(command.UserId)
            ? new CartEntity(command.UserId)
            : CartEntity.CreateGuestCart(command.SessionId!);

        // Check total quantity against stock
        var existingItem = cart.Items.FirstOrDefault(item =>
            item.ProductId == command.ProductId &&
            item.ProductVariantId == command.ProductVariantId);

        int totalQuantity = checked(
            (existingItem?.Quantity ?? 0) + command.Quantity);

        if (totalQuantity > availableStock)
            throw new InvalidOperationException(
                "Insufficient product stock.");

        // Add item
        cart.AddItem(
            command.ProductId,
            command.ProductVariantId,
            command.Quantity,
            unitPrice);

        if (isNewCart)
        {
            await _cartRepository.AddAsync(
                cart,
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
