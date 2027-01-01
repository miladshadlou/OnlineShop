using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Application.DTOs.Product;

using ProductEntity = OnlineShop.Domain.Entities.Product;

namespace OnlineShop.Application.Features.Product;

public sealed record GetProductsQuery(
    string? SearchTerm = null,
    int? CategoryId = null,
    int Page = 1,
    int PageSize = 20,
    bool IncludeInactive = false);

public sealed record GetProductByIdQuery(
    int ProductId,
    bool IncludeInactive = false);


// Product list
public sealed class GetProductsQueryHandler
    : IQueryHandler<GetProductsQuery, ProductListDto>
{
    private readonly IProductRepository _productRepository;

    public GetProductsQueryHandler(
        IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductListDto> Handle(
        GetProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1)
            throw new ArgumentOutOfRangeException(nameof(query.Page));

        if (query.PageSize < 1 || query.PageSize > 100)
            throw new ArgumentOutOfRangeException(nameof(query.PageSize));

        if (query.CategoryId.HasValue && query.CategoryId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(query.CategoryId));

        var skip = checked((query.Page - 1) * query.PageSize);

        var result = await _productRepository.SearchAsync(
            query.SearchTerm,
            query.CategoryId,
            query.IncludeInactive,
            skip,
            query.PageSize,
            cancellationToken);

        var items = result.Products
            .Select(product => MapProduct(
                product,
                query.IncludeInactive))
            .ToArray();

        return new ProductListDto
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = (int)Math.Ceiling(
                result.TotalCount / (double)query.PageSize)
        };
    }

    private static ProductDto MapProduct(
        ProductEntity product,
        bool includeInactive)
    {
        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            Stock = product.Stock,
            CategoryId = product.CategoryId,
            CategoryName = product.Category.Name,
            IsActive = product.IsActive,

            Variants = product.Variants
                .Where(x => includeInactive || x.IsActive)
                .Select(x => new ProductVariantDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Price = x.Price,
                    Stock = x.Stock,
                    IsActive = x.IsActive
                })
                .ToArray()
        };
    }
}


// Product details
public sealed class GetProductByIdQueryHandler
    : IQueryHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly IProductRepository _productRepository;

    public GetProductByIdQueryHandler(
        IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<ProductDto?> Handle(
        GetProductByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(
            query.ProductId,
            cancellationToken);

        if (product == null)
            return null;

        if (!query.IncludeInactive &&
            (!product.IsActive || !product.Category.IsActive))
        {
            return null;
        }

        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            Stock = product.Stock,
            CategoryId = product.CategoryId,
            CategoryName = product.Category.Name,
            IsActive = product.IsActive,

            Variants = product.Variants
                .Where(x => query.IncludeInactive || x.IsActive)
                .Select(x => new ProductVariantDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Price = x.Price,
                    Stock = x.Stock,
                    IsActive = x.IsActive
                })
                .ToArray()
        };
    }
}