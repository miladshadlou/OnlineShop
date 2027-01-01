using OnlineShop.Domain.Entities;

namespace OnlineShop.Application.Abstractions.Repositories;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Product>> GetByIdsAsync(
        IReadOnlyCollection<int> productIds,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyCollection<Product> Products, int TotalCount)>
        SearchAsync(
            string? searchTerm,
            int? categoryId,
            bool includeInactive,
            int skip,
            int take,
            CancellationToken cancellationToken = default);

    Task AddAsync(
        Product product,
        CancellationToken cancellationToken = default);

    void Delete(Product product);
}