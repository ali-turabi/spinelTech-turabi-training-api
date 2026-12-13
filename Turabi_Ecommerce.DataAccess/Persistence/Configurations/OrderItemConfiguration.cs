
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        // Table name and constraints
        builder.ToTable("OrderItems", table =>
        {
            table.HasCheckConstraint(
                "CK_OrderItems_Quantity",
                "[Quantity] > 0");

            table.HasCheckConstraint(
                "CK_OrderItems_UnitPrice",
                "[UnitPrice] >= 0");
        });

        // Primary Key
        builder.HasKey(oi => oi.Id);

        builder.Property(oi => oi.Id)
            .ValueGeneratedOnAdd();

        // OrderItem properties
        builder.Property(oi => oi.OrderId)
            .IsRequired();

        builder.Property(oi => oi.ProductId)
            .IsRequired();

        builder.Property(oi => oi.Quantity)
            .IsRequired();

        builder.Property(oi => oi.UnitPrice)
            .HasPrecision(18, 2)
            .IsRequired();

        // Relationship with Product
        builder.HasOne(oi => oi.Product)
            .WithMany()
            .HasForeignKey(oi => oi.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // BaseEntity properties
        builder.Property(oi => oi.CreatedAt)
            .IsRequired();

        builder.Property(oi => oi.CreatedBy)
            .HasMaxLength(256);

        builder.Property(oi => oi.UpdatedAt)
            .IsRequired(false);

        builder.Property(oi => oi.UpdatedBy)
            .HasMaxLength(256);

        builder.Property(oi => oi.IsDeleted)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(oi => oi.DeletedAt)
            .IsRequired(false);

        builder.Property(oi => oi.DeletedBy)
            .HasMaxLength(256);
    }
}
