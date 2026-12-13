
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        // Table name and constraints
        builder.ToTable("Orders", table =>
        {
            table.HasCheckConstraint(
                "CK_Orders_TotalAmount",
                "[TotalAmount] >= 0");
        });

        // Primary Key
        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .ValueGeneratedOnAdd();

        // Order properties
        builder.Property(o => o.UserId)
            .IsRequired();

        builder.Property(o => o.OrderDate)
            .IsRequired();

        builder.Property(o => o.TotalAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(o => o.Status)
            .IsRequired();

        // Relationship with User
        builder.HasOne(o => o.User)
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship with OrderItems
        builder.HasMany(o => o.OrderItems)
            .WithOne(oi => oi.Order)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        // BaseEntity properties
        builder.Property(o => o.CreatedAt)
            .IsRequired();

        builder.Property(o => o.CreatedBy)
            .HasMaxLength(256);

        builder.Property(o => o.UpdatedAt)
            .IsRequired(false);

        builder.Property(o => o.UpdatedBy)
            .HasMaxLength(256);

        builder.Property(o => o.IsDeleted)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(o => o.DeletedAt)
            .IsRequired(false);

        builder.Property(o => o.DeletedBy)
            .HasMaxLength(256);
    }
}
