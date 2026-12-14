
using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;

using CartEntity = OnlineShop.Domain.Entities.Cart;

namespace OnlineShop.Application.Features.Cart.Commands.RemoveCartItem;

public class RemoveCartItemCommandHandler
    : ICommandHandler<RemoveCartItemCommand>
{
    private readonly ICartRepository _cartRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveCartItemCommandHandler(
        ICartRepository cartRepository,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        RemoveCartItemCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ProductId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.ProductId));

        if (command.ProductVariantId.HasValue &&
            command.ProductVariantId.Value <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.ProductVariantId));

        if (string.IsNullOrWhiteSpace(command.UserId) &&
            string.IsNullOrWhiteSpace(command.SessionId))
            throw new ArgumentException(
                "UserId or SessionId must be provided.");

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

        cart.RemoveItem(
            command.ProductId,
            command.ProductVariantId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
