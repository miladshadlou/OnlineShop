using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineShop.Domain.Entities;

namespace OnlineShop.Infrastructure.Persistence.Configurations;

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .HasMaxLength(450);

        builder.Property(x => x.SessionId)
            .HasMaxLength(200);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Each user can have only one cart.
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");

        // Each guest session can have only one cart.
        builder.HasIndex(x => x.SessionId)
            .IsUnique()
            .HasFilter("[SessionId] IS NOT NULL");

        builder.ToTable(table =>
            table.HasCheckConstraint(
                "CK_Carts_Owner",
                "([UserId] IS NOT NULL AND [SessionId] IS NULL) OR " +
                "([UserId] IS NULL AND [SessionId] IS NOT NULL)"));

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}