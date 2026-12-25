
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OnlineShop.Application.Abstractions;
using OnlineShop.Application.Abstractions.Repositories;
using OnlineShop.Infrastructure.Persistence;
using OnlineShop.Infrastructure.Persistence.Repositories;

using Microsoft.AspNetCore.Identity;
using OnlineShop.Infrastructure.Identity;

using OnlineShop.Application.Abstractions.Identity;

namespace OnlineShop.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<OnlineShopDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddIdentityCore<ApplicationUser>(options =>
        {
            // User settings
            options.User.RequireUniqueEmail = true;

            // Password settings
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;

            // Lockout settings
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(5);
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<OnlineShopDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        services.AddOptions<RefreshTokenOptions>()
        .Bind(configuration.GetSection(RefreshTokenOptions.SectionName))
        .Validate(
            options => options.IdleLifetimeDays > 0,
        "IdleLifetimeDays must be greater than zero.")
        .Validate(
            options => options.AbsoluteLifetimeDays >= options.IdleLifetimeDays,
        "AbsoluteLifetimeDays must be greater than or equal to IdleLifetimeDays.")
        .ValidateOnStart();

        services.AddScoped<IUserIdentityService, UserIdentityService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
