
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

using OnlineShop.Application.DTOs.Cart;

using OnlineShop.Application.Features.Cart.Queries.GetCart;
using OnlineShop.Application.Features.Cart.Commands.AddCartItem;
using OnlineShop.Application.Features.Cart.Commands.UpdateCartItemQuantity;
using OnlineShop.Application.Features.Cart.Commands.RemoveCartItem;
using OnlineShop.Application.Features.Cart.Commands.ClearCart;
using OnlineShop.Application.Features.Cart.Commands.MergeGuestCart;

namespace OnlineShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CartController : ControllerBase
{
    private const string GuestCartSessionKey = "GuestCartSessionId";

    private readonly GetCartQueryHandler _getCartHandler;
    private readonly AddCartItemCommandHandler _addCartItemHandler;
    private readonly UpdateCartItemQuantityCommandHandler _updateQuantityHandler;
    private readonly RemoveCartItemCommandHandler _removeCartItemHandler;
    private readonly ClearCartCommandHandler _clearCartHandler;
    private readonly MergeGuestCartCommandHandler _mergeGuestCartHandler;

    public CartController(
        GetCartQueryHandler getCartHandler,
        AddCartItemCommandHandler addCartItemHandler,
        UpdateCartItemQuantityCommandHandler updateQuantityHandler,
        RemoveCartItemCommandHandler removeCartItemHandler,
        ClearCartCommandHandler clearCartHandler,
        MergeGuestCartCommandHandler mergeGuestCartHandler)
    {
        _getCartHandler = getCartHandler;
        _addCartItemHandler = addCartItemHandler;
        _updateQuantityHandler = updateQuantityHandler;
        _removeCartItemHandler = removeCartItemHandler;
        _clearCartHandler = clearCartHandler;
        _mergeGuestCartHandler = mergeGuestCartHandler;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(
        CancellationToken cancellationToken)
    {
        var owner = GetCartOwner();

        var result = await _getCartHandler.Handle(
            new GetCartQuery(owner.UserId, owner.SessionId),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("items")]
    public async Task<IActionResult> AddItem(
        [FromBody] AddCartItemDto request,
        CancellationToken cancellationToken)
    {
        var owner = GetCartOwner();

        var command = new AddCartItemCommand(
            owner.UserId,
            owner.SessionId,
            request.ProductId,
            request.ProductVariantId,
            request.Quantity);

        await _addCartItemHandler.Handle(command, cancellationToken);

        return NoContent();
    }

    [HttpPut("items/{productId:int}")]
    public async Task<IActionResult> UpdateItemQuantity(
        int productId,
        [FromBody] UpdateCartItemQuantityDto request,
        [FromQuery] int? productVariantId,
        CancellationToken cancellationToken)
    {
        var owner = GetCartOwner();

        var command = new UpdateCartItemQuantityCommand(
            owner.UserId,
            owner.SessionId,
            productId,
            productVariantId,
            request.Quantity);

        await _updateQuantityHandler.Handle(command, cancellationToken);

        return NoContent();
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<IActionResult> RemoveItem(
        int productId,
        [FromQuery] int? productVariantId,
        CancellationToken cancellationToken)
    {
        var owner = GetCartOwner();

        var command = new RemoveCartItemCommand(
            owner.UserId,
            owner.SessionId,
            productId,
            productVariantId);

        await _removeCartItemHandler.Handle(command, cancellationToken);

        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> ClearCart(
        CancellationToken cancellationToken)
    {
        var owner = GetCartOwner();

        var command = new ClearCartCommand(
            owner.UserId,
            owner.SessionId);

        await _clearCartHandler.Handle(command, cancellationToken);

        return NoContent();
    }

    [HttpPost("merge")]
    public async Task<IActionResult> MergeGuestCart(
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var sessionId = GetOrCreateGuestSessionId();

        var command = new MergeGuestCartCommand(
            userId,
            sessionId);

        await _mergeGuestCartHandler.Handle(command, cancellationToken);

        return NoContent();
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private (string? UserId, string? SessionId) GetCartOwner()
    {
        var userId = GetCurrentUserId();

        if (!string.IsNullOrWhiteSpace(userId))
            return (userId, null);

        return (null, GetOrCreateGuestSessionId());
    }

    private string GetOrCreateGuestSessionId()
    {
        var sessionId = HttpContext.Session.GetString(
            GuestCartSessionKey);

        if (string.IsNullOrWhiteSpace(sessionId))
        {
            sessionId = Guid.NewGuid().ToString("N");

            HttpContext.Session.SetString(
                GuestCartSessionKey,
                sessionId);
        }

        return sessionId;
    }
}
