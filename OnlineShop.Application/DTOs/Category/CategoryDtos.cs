namespace OnlineShop.Application.DTOs.Category;

public sealed class CategoryDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int? ParentCategoryId { get; init; }

    public bool IsActive { get; init; }
}

public sealed class CategoryTreeDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int? ParentCategoryId { get; init; }

    public bool IsActive { get; init; }

    public List<CategoryTreeDto> SubCategories { get; set; } = new();
}