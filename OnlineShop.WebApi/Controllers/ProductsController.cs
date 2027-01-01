using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OnlineShop.Application.DTOs.Product;
using OnlineShop.Application.Features.Product;
using OnlineShop.WebApi.Authorization;

namespace OnlineShop.WebApi.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly GetProductsQueryHandler _getProductsHandler;
    private readonly GetProductByIdQueryHandler _getByIdHandler;

    private readonly CreateProductCommandHandler _createHandler;
    private readonly UpdateProductCommandHandler _updateHandler;
    private readonly SetProductStatusCommandHandler _statusHandler;

    private readonly AddProductVariantCommandHandler _addVariantHandler;
    private readonly UpdateProductVariantCommandHandler _updateVariantHandler;
    private readonly SetProductVariantStatusCommandHandler _variantStatusHandler;

    public ProductsController(
        GetProductsQueryHandler getProductsHandler,
        GetProductByIdQueryHandler getByIdHandler,
        CreateProductCommandHandler createHandler,
        UpdateProductCommandHandler updateHandler,
        SetProductStatusCommandHandler statusHandler,
        AddProductVariantCommandHandler addVariantHandler,
        UpdateProductVariantCommandHandler updateVariantHandler,
        SetProductVariantStatusCommandHandler variantStatusHandler)
    {
        _getProductsHandler = getProductsHandler;
        _getByIdHandler = getByIdHandler;
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _statusHandler = statusHandler;
        _addVariantHandler = addVariantHandler;
        _updateVariantHandler = updateVariantHandler;
        _variantStatusHandler = variantStatusHandler;
    }

    // GET: api/products
    [AllowAnonymous]
    [OptionalBearer]
    [HttpGet]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? searchTerm,
        [FromQuery] int? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (includeInactive && !User.IsInRole("Admin"))
            return Forbid();

        var result = await _getProductsHandler.Handle(
            new GetProductsQuery(
                searchTerm,
                categoryId,
                page,
                pageSize,
                includeInactive),
            cancellationToken);

        return Ok(result);
    }

    // GET: api/products/5
    [AllowAnonymous]
    [OptionalBearer]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (includeInactive && !User.IsInRole("Admin"))
            return Forbid();

        var result = await _getByIdHandler.Handle(
            new GetProductByIdQuery(id, includeInactive),
            cancellationToken);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    // POST: api/products
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _createHandler.Handle(
            new CreateProductCommand(
                request.Name,
                request.Description,
                request.Price,
                request.Stock,
                request.CategoryId),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            new { id });
    }

    // PUT: api/products/5
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        await _updateHandler.Handle(
            new UpdateProductCommand(
                id,
                request.Name,
                request.Description,
                request.Price,
                request.Stock,
                request.CategoryId),
            cancellationToken);

        return NoContent();
    }

    // PATCH: api/products/5/status
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(
        int id,
        [FromBody] SetProductStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _statusHandler.Handle(
            new SetProductStatusCommand(
                id,
                request.IsActive),
            cancellationToken);

        return NoContent();
    }

    // POST: api/products/5/variants
    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/variants")]
    public async Task<IActionResult> AddVariant(
        int id,
        [FromBody] CreateProductVariantRequest request,
        CancellationToken cancellationToken)
    {
        var variantId = await _addVariantHandler.Handle(
            new AddProductVariantCommand(
                id,
                request.Name,
                request.Price,
                request.Stock),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            new { id = variantId });
    }

    // PUT: api/products/5/variants/2
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/variants/{variantId:int}")]
    public async Task<IActionResult> UpdateVariant(
        int id,
        int variantId,
        [FromBody] UpdateProductVariantRequest request,
        CancellationToken cancellationToken)
    {
        await _updateVariantHandler.Handle(
            new UpdateProductVariantCommand(
                id,
                variantId,
                request.Name,
                request.Price,
                request.Stock),
            cancellationToken);

        return NoContent();
    }

    // PATCH: api/products/5/variants/2/status
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/variants/{variantId:int}/status")]
    public async Task<IActionResult> SetVariantStatus(
        int id,
        int variantId,
        [FromBody] SetProductStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _variantStatusHandler.Handle(
            new SetProductVariantStatusCommand(
                id,
                variantId,
                request.IsActive),
            cancellationToken);

        return NoContent();
    }
}