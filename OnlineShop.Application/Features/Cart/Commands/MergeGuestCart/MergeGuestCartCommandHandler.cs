
using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;

namespace OnlineShop.Application.Features.Cart.Commands.MergeGuestCart;

public class MergeGuestCartCommandHandler
    : ICommandHandler<MergeGuestCartCommand>
{
    private readonly ICartRepository _cartRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MergeGuestCartCommandHandler(
        ICartRepository cartRepository,
        IUnitOfWork unitOfWork)
    {
        _cartRepository = cartRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        MergeGuestCartCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
            throw new ArgumentException(
                "UserId cannot be empty.");

        if (string.IsNullOrWhiteSpace(command.SessionId))
            throw new ArgumentException(
                "SessionId cannot be empty.");

        var guestCart = await _cartRepository.GetBySessionIdAsync(
            command.SessionId,
            cancellationToken);

        if (guestCart == null || guestCart.Items.Count == 0)
            return;

        var userCart = await _cartRepository.GetByUserIdAsync(
            command.UserId,
            cancellationToken);

        if (userCart == null)
        {
            // Transfer guest cart ownership to the user.
            guestCart.AssignToUser(command.UserId);
        }
        else
        {
            foreach (var guestItem in guestCart.Items)
            {
                var existingItem = userCart.Items.FirstOrDefault(item =>
                    item.ProductId == guestItem.ProductId &&
                    item.ProductVariantId == guestItem.ProductVariantId);

                // Skip items that already exist in user's cart.
                if (existingItem != null)
                    continue;

                userCart.AddItem(
                    guestItem.ProductId,
                    guestItem.ProductVariantId,
                    guestItem.Quantity,
                    guestItem.UnitPrice);
            }

            _cartRepository.Delete(guestCart);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
