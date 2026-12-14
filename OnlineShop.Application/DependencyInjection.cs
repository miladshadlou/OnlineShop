
using Microsoft.Extensions.DependencyInjection;

using OnlineShop.Application.Features.Cart.Queries.GetCart;
using OnlineShop.Application.Features.Cart.Commands.AddCartItem;
using OnlineShop.Application.Features.Cart.Commands.UpdateCartItemQuantity;
using OnlineShop.Application.Features.Cart.Commands.RemoveCartItem;
using OnlineShop.Application.Features.Cart.Commands.ClearCart;
using OnlineShop.Application.Features.Cart.Commands.MergeGuestCart;

namespace OnlineShop.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<GetCartQueryHandler>();

        services.AddScoped<AddCartItemCommandHandler>();
        services.AddScoped<UpdateCartItemQuantityCommandHandler>();
        services.AddScoped<RemoveCartItemCommandHandler>();
        services.AddScoped<ClearCartCommandHandler>();
        services.AddScoped<MergeGuestCartCommandHandler>();

        return services;
    }
}
