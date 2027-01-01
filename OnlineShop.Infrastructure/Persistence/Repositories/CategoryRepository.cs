using Microsoft.EntityFrameworkCore;

using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Domain.Entities;

namespace OnlineShop.Infrastructure.Persistence.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly OnlineShopDbContext _context;

    public CategoryRepository(OnlineShopDbContext context)
    {
        _context = context;
    }

    public async Task<Category?> GetByIdAsync(
        int categoryId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .FirstOrDefaultAsync(
                x => x.Id == categoryId,
                cancellationToken);
    }

    public async Task<IReadOnlyCollection<Category>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsByNameAsync(
        string name,
        int? parentCategoryId,
        int? excludeCategoryId = null,
        CancellationToken cancellationToken = default)
    {
        return _context.Categories.AnyAsync(
            x => x.Name == name &&
                 x.ParentCategoryId == parentCategoryId &&
                 (!excludeCategoryId.HasValue ||
                  x.Id != excludeCategoryId.Value),
            cancellationToken);
    }

    public Task<bool> HasProductsAsync(
        int categoryId,
        CancellationToken cancellationToken = default)
    {
        return _context.Products.AnyAsync(
            x => x.CategoryId == categoryId,
            cancellationToken);
    }

    public Task<bool> HasSubCategoriesAsync(
        int categoryId,
        CancellationToken cancellationToken = default)
    {
        return _context.Categories.AnyAsync(
            x => x.ParentCategoryId == categoryId,
            cancellationToken);
    }

    public async Task AddAsync(
        Category category,
        CancellationToken cancellationToken = default)
    {
        await _context.Categories.AddAsync(
            category,
            cancellationToken);
    }

    public void Delete(Category category)
    {
        _context.Categories.Remove(category);
    }
}