using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;
using CategoryEntity = OnlineShop.Domain.Entities.Category;
namespace OnlineShop.Application.Features.Category;

// Commands
public record CreateCategoryCommand(
    string Name,
    string? Description,
    int? ParentCategoryId);

public record UpdateCategoryCommand(
    int CategoryId,
    string Name,
    string? Description,
    int? ParentCategoryId);

public record DeleteCategoryCommand(int CategoryId);

public record SetCategoryStatusCommand(
    int CategoryId,
    bool IsActive);


// Create
public sealed class CreateCategoryCommandHandler
    : ICommandHandler<CreateCategoryCommand, int>
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCategoryCommandHandler(
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(
        CreateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);

        var name = command.Name.Trim();

        if (command.ParentCategoryId.HasValue)
        {
            var parent = await _categoryRepository.GetByIdAsync(
                command.ParentCategoryId.Value,
                cancellationToken);

            if (parent == null)
                throw new KeyNotFoundException(
                    "Parent category was not found.");
        }

        var exists = await _categoryRepository.ExistsByNameAsync(
            name,
            command.ParentCategoryId,
            cancellationToken: cancellationToken);

        if (exists)
            throw new InvalidOperationException(
                "A category with this name already exists.");

        var category = new CategoryEntity(
            name,
            command.Description,
            command.ParentCategoryId);

        await _categoryRepository.AddAsync(
            category,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return category.Id;
    }
}


// Update
public sealed class UpdateCategoryCommandHandler
    : ICommandHandler<UpdateCategoryCommand>
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCategoryCommandHandler(
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        UpdateCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Name);

        var category = await _categoryRepository.GetByIdAsync(
            command.CategoryId,
            cancellationToken);

        if (category == null)
            throw new KeyNotFoundException(
                "Category was not found.");

        var name = command.Name.Trim();

        var exists = await _categoryRepository.ExistsByNameAsync(
            name,
            command.ParentCategoryId,
            command.CategoryId,
            cancellationToken);

        if (exists)
            throw new InvalidOperationException(
                "A category with this name already exists.");

        if (command.ParentCategoryId.HasValue)
        {
            var parent = await _categoryRepository.GetByIdAsync(
                command.ParentCategoryId.Value,
                cancellationToken);

            if (parent == null)
                throw new KeyNotFoundException(
                    "Parent category was not found.");

            if (parent.Id == category.Id)
                throw new InvalidOperationException(
                    "A category cannot be its own parent.");

            // Load the category tree to prevent circular references.
            var allCategories = await _categoryRepository.GetAllAsync(
                cancellationToken);

            var childrenByParent = allCategories
                .Where(x => x.ParentCategoryId.HasValue)
                .GroupBy(x => x.ParentCategoryId!.Value)
                .ToDictionary(x => x.Key, x => x.ToList());

            var visited = new HashSet<int>();
            var pending = new Stack<int>();

            pending.Push(category.Id);

            while (pending.Count > 0)
            {
                var currentId = pending.Pop();

                if (!childrenByParent.TryGetValue(
                    currentId, out var children))
                    continue;

                foreach (var child in children)
                {
                    if (child.Id == command.ParentCategoryId.Value)
                    {
                        throw new InvalidOperationException(
                            "A category cannot be moved under its own descendant.");
                    }

                    if (visited.Add(child.Id))
                        pending.Push(child.Id);
                }
            }
        }

        category.UpdateDetails(
            name,
            command.Description);

        category.ChangeParent(command.ParentCategoryId);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}


// Delete
public sealed class DeleteCategoryCommandHandler
    : ICommandHandler<DeleteCategoryCommand>
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCategoryCommandHandler(
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        DeleteCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var category = await _categoryRepository.GetByIdAsync(
            command.CategoryId,
            cancellationToken);

        if (category == null)
            throw new KeyNotFoundException(
                "Category was not found.");

        var hasProducts = await _categoryRepository.HasProductsAsync(
            command.CategoryId,
            cancellationToken);

        if (hasProducts)
            throw new InvalidOperationException(
                "Cannot delete a category that contains products.");

        var hasSubCategories =
            await _categoryRepository.HasSubCategoriesAsync(
                command.CategoryId,
                cancellationToken);

        if (hasSubCategories)
            throw new InvalidOperationException(
                "Cannot delete a category that contains subcategories.");

        _categoryRepository.Delete(category);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}


// Activate / Deactivate
public sealed class SetCategoryStatusCommandHandler
    : ICommandHandler<SetCategoryStatusCommand>
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SetCategoryStatusCommandHandler(
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        SetCategoryStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var category = await _categoryRepository.GetByIdAsync(
            command.CategoryId,
            cancellationToken);

        if (category == null)
            throw new KeyNotFoundException(
                "Category was not found.");

        if (command.IsActive)
            category.Activate();
        else
            category.Deactivate();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}