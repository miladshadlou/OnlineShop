using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using OnlineShop.Application.DTOs.Category;
using OnlineShop.Application.Features.Category;
using OnlineShop.WebApi.Authorization;

namespace OnlineShop.WebApi.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly CreateCategoryCommandHandler _createHandler;
    private readonly UpdateCategoryCommandHandler _updateHandler;
    private readonly DeleteCategoryCommandHandler _deleteHandler;
    private readonly SetCategoryStatusCommandHandler _statusHandler;
    private readonly GetCategoryTreeQueryHandler _treeHandler;
    private readonly GetCategoryByIdQueryHandler _getByIdHandler;

    public CategoriesController(
        CreateCategoryCommandHandler createHandler,
        UpdateCategoryCommandHandler updateHandler,
        DeleteCategoryCommandHandler deleteHandler,
        SetCategoryStatusCommandHandler statusHandler,
        GetCategoryTreeQueryHandler treeHandler,
        GetCategoryByIdQueryHandler getByIdHandler)
    {
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _deleteHandler = deleteHandler;
        _statusHandler = statusHandler;
        _treeHandler = treeHandler;
        _getByIdHandler = getByIdHandler;
    }

    // GET: api/categories/tree
    [AllowAnonymous]
    [OptionalBearer]
    [HttpGet("tree")]
    public async Task<IActionResult> GetTree(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (includeInactive && !User.IsInRole("Admin"))
            return Forbid();

        var result = await _treeHandler.Handle(
            new GetCategoryTreeQuery(includeInactive),
            cancellationToken);

        return Ok(result);
    }

    // GET: api/categories/5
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
            new GetCategoryByIdQuery(id, includeInactive),
            cancellationToken);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    // POST: api/categories
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _createHandler.Handle(
            new CreateCategoryCommand(
                request.Name,
                request.Description,
                request.ParentCategoryId),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id },
            new { id });
    }

    // PUT: api/categories/5
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        await _updateHandler.Handle(
            new UpdateCategoryCommand(
                id,
                request.Name,
                request.Description,
                request.ParentCategoryId),
            cancellationToken);

        return NoContent();
    }

    // DELETE: api/categories/5
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await _deleteHandler.Handle(
            new DeleteCategoryCommand(id),
            cancellationToken);

        return NoContent();
    }

    // PATCH: api/categories/5/status
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(
        int id,
        [FromBody] SetCategoryStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _statusHandler.Handle(
            new SetCategoryStatusCommand(
                id,
                request.IsActive),
            cancellationToken);

        return NoContent();
    }
}