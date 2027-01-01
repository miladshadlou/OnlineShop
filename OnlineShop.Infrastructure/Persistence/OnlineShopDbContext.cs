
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

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");

            entity.HasKey(x => x.Id);

            // UserId
            entity.Property(x => x.UserId)
                .IsRequired()
                .HasMaxLength(450);

            // TokenHash
            entity.Property(x => x.TokenHash)
                .IsRequired()
                .HasMaxLength(128);

            // ReplacedByTokenHash
            entity.Property(x => x.ReplacedByTokenHash)
                .HasMaxLength(128);

            // Relationship with ApplicationUser
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            entity.HasIndex(x => x.TokenHash)
                .IsUnique();

            entity.HasIndex(x => x.UserId);

            entity.HasIndex(x => x.TokenFamilyId);
        });

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(OnlineShopDbContext).Assembly);
    }
}
