using Microsoft.EntityFrameworkCore;
using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Domain.Entities;

namespace OnlineShop.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly OnlineShopDbContext _context;

    public ProductRepository(OnlineShopDbContext context)
    {
        _context = context;
    }

    public async Task<Product?> GetByIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Include(product => product.Variants)
            .FirstOrDefaultAsync(
                product => product.Id == productId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Include(product => product.Variants)
            .Where(product => productIds.Contains(product.Id))
            .ToListAsync(cancellationToken);
    }
}