using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Application.DTOs.Category;

namespace OnlineShop.Application.Features.Category;

// Queries
public record GetCategoryTreeQuery(bool IncludeInactive = false);

public record GetCategoryByIdQuery(
    int CategoryId,
    bool IncludeInactive = false);


// Get category tree
public sealed class GetCategoryTreeQueryHandler
    : IQueryHandler<
        GetCategoryTreeQuery,
        IReadOnlyCollection<CategoryTreeDto>>
{
    private readonly ICategoryRepository _categoryRepository;

    public GetCategoryTreeQueryHandler(
        ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IReadOnlyCollection<CategoryTreeDto>> Handle(
        GetCategoryTreeQuery query,
        CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllAsync(
            cancellationToken);

        var filteredCategories = query.IncludeInactive
            ? categories
            : categories.Where(x => x.IsActive).ToArray();

        var nodes = filteredCategories.ToDictionary(
            category => category.Id,
            category => new CategoryTreeDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                ParentCategoryId = category.ParentCategoryId,
                IsActive = category.IsActive
            });

        var roots = new List<CategoryTreeDto>();

        foreach (var category in filteredCategories)
        {
            var node = nodes[category.Id];

            if (category.ParentCategoryId == null)
            {
                roots.Add(node);
            }
            else if (nodes.TryGetValue(
                category.ParentCategoryId.Value,
                out var parent))
            {
                parent.SubCategories.Add(node);
            }
        }

        return roots;
    }
}


// Get category by ID
public sealed class GetCategoryByIdQueryHandler
    : IQueryHandler<GetCategoryByIdQuery, CategoryDto?>
{
    private readonly ICategoryRepository _categoryRepository;

    public GetCategoryByIdQueryHandler(
        ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<CategoryDto?> Handle(
        GetCategoryByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(
            query.CategoryId,
            cancellationToken);

        if (category == null)
            return null;

        if (!query.IncludeInactive && !category.IsActive)
            return null;

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            ParentCategoryId = category.ParentCategoryId,
            IsActive = category.IsActive
        };
    }
}