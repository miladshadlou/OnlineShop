namespace OnlineShop.Domain.Entities;

public class Category
{
    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public int? ParentCategoryId { get; private set; }

    public Category? ParentCategory { get; private set; }

    public bool IsActive { get; private set; } = true;

    private readonly List<Category> _subCategories = new();

    public IReadOnlyCollection<Category> SubCategories =>
        _subCategories.AsReadOnly();

    // For EF Core
    private Category() { }

    public Category(
        string name,
        string? description = null,
        int? parentCategoryId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name cannot be empty.");

        if (parentCategoryId.HasValue && parentCategoryId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(parentCategoryId));

        Name = name.Trim();
        Description = description?.Trim();
        ParentCategoryId = parentCategoryId;
    }

    public void UpdateDetails(
        string name,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name cannot be empty.");

        Name = name.Trim();
        Description = description?.Trim();
    }

    public void ChangeParent(int? parentCategoryId)
    {
        if (parentCategoryId.HasValue &&
            parentCategoryId.Value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parentCategoryId));
        }

        ParentCategoryId = parentCategoryId;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}