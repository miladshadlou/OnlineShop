using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;

using ProductEntity = OnlineShop.Domain.Entities.Product;

namespace OnlineShop.Application.Features.Product;

public sealed record CreateProductCommand(
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    int CategoryId);

public sealed record UpdateProductCommand(
    int ProductId,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    int CategoryId);

public sealed record SetProductStatusCommand(
    int ProductId,
    bool IsActive);

public sealed record AddProductVariantCommand(
    int ProductId,
    string Name,
    decimal Price,
    int Stock);

public sealed record UpdateProductVariantCommand(
    int ProductId,
    int VariantId,
    string Name,
    decimal Price,
    int Stock);

public sealed record SetProductVariantStatusCommand(
    int ProductId,
    int VariantId,
    bool IsActive);


// Create product
public sealed class CreateProductCommandHandler
    : ICommandHandler<CreateProductCommand, int>
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(
        CreateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var category = await _categoryRepository.GetByIdAsync(
            command.CategoryId,
            cancellationToken);

        if (category == null || !category.IsActive)
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");

        var product = new ProductEntity(
            command.Name,
            command.Description,
            command.Price,
            command.Stock,
            command.CategoryId);

        await _productRepository.AddAsync(
            product,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return product.Id;
    }
}


// Update product
public sealed class UpdateProductCommandHandler
    : ICommandHandler<UpdateProductCommand>
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProductCommandHandler(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        UpdateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null)
            throw new KeyNotFoundException("Product was not found.");

        var category = await _categoryRepository.GetByIdAsync(
            command.CategoryId,
            cancellationToken);

        if (category == null || !category.IsActive)
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");

        product.UpdateDetails(
            command.Name,
            command.Description);

        product.ChangeCategory(command.CategoryId);
        product.UpdatePrice(command.Price);
        product.SetStock(command.Stock);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}


// Product status
public sealed class SetProductStatusCommandHandler
    : ICommandHandler<SetProductStatusCommand>
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SetProductStatusCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        SetProductStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null)
            throw new KeyNotFoundException("Product was not found.");

        if (command.IsActive)
            product.Activate();
        else
            product.Deactivate();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}


// Add variant
public sealed class AddProductVariantCommandHandler
    : ICommandHandler<AddProductVariantCommand, int>
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddProductVariantCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int> Handle(
        AddProductVariantCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null)
            throw new KeyNotFoundException("Product was not found.");

        var variant = product.AddVariant(
            command.Name,
            command.Price,
            command.Stock);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return variant.Id;
    }
}


// Update variant
public sealed class UpdateProductVariantCommandHandler
    : ICommandHandler<UpdateProductVariantCommand>
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateProductVariantCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        UpdateProductVariantCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null)
            throw new KeyNotFoundException("Product was not found.");

        var variant = product.Variants.FirstOrDefault(
            x => x.Id == command.VariantId);

        if (variant == null)
            throw new KeyNotFoundException("Product variant was not found.");

        var duplicateName = product.Variants.Any(
            x => x.Id != variant.Id &&
                 string.Equals(
                     x.Name,
                     command.Name.Trim(),
                     StringComparison.OrdinalIgnoreCase));

        if (duplicateName)
            throw new InvalidOperationException(
                "A variant with this name already exists.");

        variant.UpdateDetails(command.Name, command.Price);
        variant.SetStock(command.Stock);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}


// Variant status
public sealed class SetProductVariantStatusCommandHandler
    : ICommandHandler<SetProductVariantStatusCommand>
{
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SetProductVariantStatusCommandHandler(
        IProductRepository productRepository,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(
        SetProductVariantStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(
            command.ProductId,
            cancellationToken);

        if (product == null)
            throw new KeyNotFoundException("Product was not found.");

        var variant = product.Variants.FirstOrDefault(
            x => x.Id == command.VariantId);

        if (variant == null)
            throw new KeyNotFoundException("Product variant was not found.");

        if (command.IsActive)
            variant.Activate();
        else
            variant.Deactivate();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}