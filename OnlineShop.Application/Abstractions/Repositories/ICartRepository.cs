using OnlineShop.Domain.Entities;

namespace OnlineShop.Application.Abstractions.Repositories;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<Cart?> GetBySessionIdAsync(
        string sessionId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Cart cart,
        CancellationToken cancellationToken = default);

    void Delete(Cart cart);
}