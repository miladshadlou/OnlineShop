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
            .Include(x => x.Category)
            .Include(x => x.Variants)
            .FirstOrDefaultAsync(
                x => x.Id == productId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .Include(x => x.Variants)
            .Where(x => productIds.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyCollection<Product> Products, int TotalCount)>
        SearchAsync(
            string? searchTerm,
            int? categoryId,
            bool includeInactive,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = _context.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.Variants);

        if (!includeInactive)
        {
            query = query.Where(x =>
                x.IsActive && x.Category.IsActive);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x =>
                x.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();

            query = query.Where(x => x.Name.Contains(term));
        }

        var totalCount = await query.CountAsync(
            cancellationToken);

        var products = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (products, totalCount);
    }

    public async Task AddAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        await _context.Products.AddAsync(
            product,
            cancellationToken);
    }

    public void Delete(Product product)
    {
        _context.Products.Remove(product);
    }
}