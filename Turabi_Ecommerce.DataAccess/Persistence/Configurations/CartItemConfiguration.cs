
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems");

        builder.HasKey(ci => ci.Id);

        builder.Property(ci => ci.Quantity)
            .IsRequired();

        builder.ToTable(t =>
            t.HasCheckConstraint(
                "CK_CartItems_Quantity",
                "[Quantity] > 0"));

        builder.HasIndex(ci => new
        {
            ci.CartId,
            ci.ProductId
        }).IsUnique();

        builder.HasOne(ci => ci.Product)
            .WithMany()
            .HasForeignKey(ci => ci.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
