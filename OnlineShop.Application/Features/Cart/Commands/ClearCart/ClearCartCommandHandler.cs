
using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;

using CartEntity = OnlineShop.Domain.Entities.Cart;

namespace OnlineShop.Application.Features.Cart.Commands.ClearCart;

public class ClearCartCommandHandler
    : ICommandHandler<ClearCartCommand>
{
    private readonly ICartRepository _cartRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ClearCartCommandHandler(
        ICartRepository cartRepository,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        ClearCartCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId) &&
            string.IsNullOrWhiteSpace(command.SessionId))
        {
            throw new ArgumentException(
                "UserId or SessionId must be provided.");
        }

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

        if (cart == null || cart.Items.Count == 0)
            return;

        cart.ClearCart();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
