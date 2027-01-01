namespace OnlineShop.Application.DTOs.Product;

public sealed class ProductDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public IReadOnlyCollection<ProductVariantDto> Variants { get; init; }
        = Array.Empty<ProductVariantDto>();
}

public sealed class ProductVariantDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public bool IsActive { get; init; }
}

public sealed class ProductListDto
{
    public IReadOnlyCollection<ProductDto> Items { get; init; }
        = Array.Empty<ProductDto>();

    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}