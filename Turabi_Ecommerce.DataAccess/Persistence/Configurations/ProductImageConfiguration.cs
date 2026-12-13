using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages", table =>
            table.HasCheckConstraint("CK_ProductImages_DisplayOrder", "[DisplayOrder] >= 0"));
        builder.Property(i => i.ImagePath).HasMaxLength(240).IsRequired();
        builder.Property(i => i.CreatedBy).HasMaxLength(256);
        builder.Property(i => i.UpdatedBy).HasMaxLength(256);
        builder.Property(i => i.DeletedBy).HasMaxLength(256);
        builder.HasIndex(i => i.ImagePath).IsUnique();
        builder.HasIndex(i => i.ProductId).IsUnique().HasFilter("[IsPrimary] = 1 AND [IsDeleted] = 0");
        builder.HasIndex(i => new { i.ProductId, i.IsDeleted, i.DisplayOrder });
        builder.HasOne(i => i.Product).WithMany(p => p.Images)
            .HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
