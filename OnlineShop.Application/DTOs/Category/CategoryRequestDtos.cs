using System.ComponentModel.DataAnnotations;

namespace OnlineShop.Application.DTOs.Category;

public sealed class CreateCategoryRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public int? ParentCategoryId { get; set; }
}

public sealed class UpdateCategoryRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public int? ParentCategoryId { get; set; }
}

public sealed class SetCategoryStatusRequest
{
    public bool IsActive { get; set; }
}