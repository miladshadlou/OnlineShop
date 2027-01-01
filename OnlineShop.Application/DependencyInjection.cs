using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

using OnlineShop.Application.Features.Authentication.Validators;
using OnlineShop.Application.Features.Authentication.Commands.Register;
using OnlineShop.Application.Features.Authentication.Commands.Login;
using OnlineShop.Application.Features.Authentication.Commands.ChangePassword;
using OnlineShop.Application.Features.Authentication.Commands.ForgotPassword;
using OnlineShop.Application.Features.Authentication.Commands.ResetPassword;
using OnlineShop.Application.Features.Authentication.Commands.Refresh;
using OnlineShop.Application.Features.Authentication.Commands.Logout;

using OnlineShop.Application.Features.Cart.Commands.AddCartItem;
using OnlineShop.Application.Features.Cart.Commands.ClearCart;
using OnlineShop.Application.Features.Cart.Commands.MergeGuestCart;
using OnlineShop.Application.Features.Cart.Commands.RemoveCartItem;
using OnlineShop.Application.Features.Cart.Commands.UpdateCartItemQuantity;
using OnlineShop.Application.Features.Cart.Queries.GetCart;
using OnlineShop.Application.Features.Category;
using OnlineShop.Application.Features.Product;

namespace OnlineShop.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestDtoValidator>();

        services.AddScoped<RegisterUserCommandHandler>();
        services.AddScoped<LoginUserCommandHandler>();

        services.AddScoped<ChangePasswordCommandHandler>();
        services.AddScoped<ForgotPasswordCommandHandler>();
        services.AddScoped<ResetPasswordCommandHandler>();

        services.AddScoped<RefreshUserCommandHandler>();
        services.AddScoped<LogoutUserCommandHandler>();

        services.AddScoped<GetCartQueryHandler>();
        services.AddScoped<AddCartItemCommandHandler>();
        services.AddScoped<UpdateCartItemQuantityCommandHandler>();
        services.AddScoped<RemoveCartItemCommandHandler>();
        services.AddScoped<ClearCartCommandHandler>();
        services.AddScoped<MergeGuestCartCommandHandler>();

        // Category
        services.AddScoped<CreateCategoryCommandHandler>();
        services.AddScoped<UpdateCategoryCommandHandler>();
        services.AddScoped<DeleteCategoryCommandHandler>();
        services.AddScoped<SetCategoryStatusCommandHandler>();

        services.AddScoped<GetCategoryTreeQueryHandler>();
        services.AddScoped<GetCategoryByIdQueryHandler>();

        // Product
        services.AddScoped<CreateProductCommandHandler>();
        services.AddScoped<UpdateProductCommandHandler>();
        services.AddScoped<SetProductStatusCommandHandler>();

        services.AddScoped<AddProductVariantCommandHandler>();
        services.AddScoped<UpdateProductVariantCommandHandler>();
        services.AddScoped<SetProductVariantStatusCommandHandler>();

        services.AddScoped<GetProductsQueryHandler>();
        services.AddScoped<GetProductByIdQueryHandler>();

        return services;
    }
}