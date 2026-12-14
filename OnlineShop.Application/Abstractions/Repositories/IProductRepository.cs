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
}