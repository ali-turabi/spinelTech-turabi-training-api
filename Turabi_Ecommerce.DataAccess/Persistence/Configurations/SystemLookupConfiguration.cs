
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class SystemLookupConfiguration
    : IEntityTypeConfiguration<SystemLookup>
{
    public void Configure(EntityTypeBuilder<SystemLookup> builder)
    {
        builder.ToTable("SystemLookups");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Code)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.NumericValue);

        builder.Property(x => x.Subject)
            .HasMaxLength(300);

        builder.Property(x => x.Body)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.HasIndex(x => new { x.Type, x.Code })
            .IsUnique()
            .HasDatabaseName("UQ_SystemLookups_Type_Code");

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(256);

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(256);

        builder.Property(x => x.DeletedBy)
            .HasMaxLength(256);

        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
