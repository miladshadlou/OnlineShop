
using Microsoft.EntityFrameworkCore;
using OnlineShop.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using OnlineShop.Infrastructure.Identity;

namespace OnlineShop.Infrastructure.Persistence;

public class OnlineShopDbContext : IdentityDbContext<ApplicationUser>
{
    public OnlineShopDbContext(
        DbContextOptions<OnlineShopDbContext> options)
        : base(options)
    {
    }

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductVariant> ProductVariants =>
        Set<ProductVariant>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(OnlineShopDbContext).Assembly);
    }
}
