using OnlineShop.Domain.Entities;

namespace OnlineShop.Application.Abstractions.Repositories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(
        int categoryId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Category>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(
        string name,
        int? parentCategoryId,
        int? excludeCategoryId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasProductsAsync(
        int categoryId,
        CancellationToken cancellationToken = default);

    Task<bool> HasSubCategoriesAsync(
        int categoryId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Category category,
        CancellationToken cancellationToken = default);

    void Delete(Category category);
}