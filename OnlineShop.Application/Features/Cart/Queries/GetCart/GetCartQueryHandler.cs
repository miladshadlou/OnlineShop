
using OnlineShop.Application.Abstractions.Messaging;
using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Application.DTOs.Cart;

using CartEntity = OnlineShop.Domain.Entities.Cart;

namespace OnlineShop.Application.Features.Cart.Queries.GetCart;

public class GetCartQueryHandler
    : IQueryHandler<GetCartQuery, CartDto>
{
    private readonly ICartRepository _cartRepository;
    private readonly IProductRepository _productRepository;

    public GetCartQueryHandler(
        ICartRepository cartRepository,
        IProductRepository productRepository)
    {
        _cartRepository = cartRepository;
        _productRepository = productRepository;
    }

    public async Task<CartDto> Handle(
        GetCartQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.UserId) &&
            string.IsNullOrWhiteSpace(query.SessionId))
        {
            throw new ArgumentException(
                "UserId or SessionId must be provided.");
        }

        CartEntity? cart;

        if (!string.IsNullOrWhiteSpace(query.UserId))
        {
            cart = await _cartRepository.GetByUserIdAsync(
                query.UserId,
                cancellationToken);
        }
        else
        {
            cart = await _cartRepository.GetBySessionIdAsync(
                query.SessionId!,
                cancellationToken);
        }

        if (cart == null || cart.Items.Count == 0)
            return new CartDto();

        var productIds = cart.Items
            .Select(item => item.ProductId)
            .Distinct()
            .ToArray();

        var products = await _productRepository.GetByIdsAsync(
            productIds,
            cancellationToken);

        var productDictionary = products.ToDictionary(
            product => product.Id);

        var itemDtos = new List<CartItemDto>();

        foreach (var item in cart.Items)
        {
            decimal unitPrice = item.UnitPrice;
            string productName = string.Empty;
            string? variantName = null;
            bool isAvailable = false;

            if (productDictionary.TryGetValue(
                item.ProductId, out var product))
            {
                productName = product.Name;

                if (item.ProductVariantId.HasValue)
                {
                    var variant = product.Variants.FirstOrDefault(
                        v => v.Id == item.ProductVariantId.Value);

                    if (variant != null)
                    {
                        variantName = variant.Name;
                        unitPrice = variant.Price;

                        isAvailable =
                            product.IsActive &&
                            variant.IsActive &&
                            variant.Stock >= item.Quantity;
                    }
                }
                else if (!product.Variants.Any())
                {
                    unitPrice = product.Price;

                    isAvailable =
                        product.IsActive &&
                        product.Stock >= item.Quantity;
                }
            }

            itemDtos.Add(new CartItemDto
            {
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                ProductName = productName,
                VariantName = variantName,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                TotalPrice = unitPrice * item.Quantity,
                IsAvailable = isAvailable
            });
        }

        return new CartDto
        {
            Items = itemDtos,
            TotalQuantity = itemDtos.Sum(item => item.Quantity),
            TotalPrice = itemDtos.Sum(item => item.TotalPrice)
        };
    }
}
