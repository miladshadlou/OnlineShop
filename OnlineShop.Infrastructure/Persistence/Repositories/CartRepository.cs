using Microsoft.EntityFrameworkCore;
using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Domain.Entities;

namespace OnlineShop.Infrastructure.Persistence.Repositories;

public class CartRepository : ICartRepository
{
    private readonly OnlineShopDbContext _context;

    public CartRepository(OnlineShopDbContext context)
    {
        _context = context;
    }

    public async Task<Cart?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.UserId == userId,
                cancellationToken);
    }

    public async Task<Cart?> GetBySessionIdAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Carts
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(
                cart => cart.SessionId == sessionId,
                cancellationToken);
    }

    public async Task AddAsync(
        Cart cart,
        CancellationToken cancellationToken = default)
    {
        await _context.Carts.AddAsync(cart, cancellationToken);
    }

    public void Delete(Cart cart)
    {
        _context.Carts.Remove(cart);
    }
}