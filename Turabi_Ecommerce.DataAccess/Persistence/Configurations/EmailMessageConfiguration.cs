
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class EmailMessageConfiguration
    : IEntityTypeConfiguration<EmailMessage>
{
    public void Configure(EntityTypeBuilder<EmailMessage> builder)
    {
        builder.ToTable("EmailMessages");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .ValueGeneratedOnAdd();

        builder.Property(e => e.ToEmail)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(e => e.Subject)
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(e => e.Body)
            .HasColumnType("nvarchar(max)")
            .IsRequired();

        builder.Property(e => e.Status)
            .HasMaxLength(20)
            .HasDefaultValue("Pending")
            .IsRequired();

        builder.Property(e => e.RetryCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(e => e.NextAttemptAt)
            .IsRequired(false);

        builder.Property(e => e.SentAt)
            .IsRequired(false);

        builder.Property(e => e.LastError)
            .HasMaxLength(2000);

        // Relationship with User
        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        // Relationship with SystemLookup
        builder.HasOne(e => e.SystemLookup)
            .WithMany()
            .HasForeignKey(e => e.SystemLookupId)
            .OnDelete(DeleteBehavior.NoAction);

        // Index
        builder.HasIndex(e => new
        {
            e.Status,
            e.NextAttemptAt
        })
        .HasDatabaseName(
            "IX_EmailMessages_Status_NextAttemptAt");

        // BaseEntity properties
        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.Property(e => e.CreatedBy)
            .HasMaxLength(256);

        builder.Property(e => e.UpdatedAt)
            .IsRequired(false);

        builder.Property(e => e.UpdatedBy)
            .HasMaxLength(256);

        builder.Property(e => e.IsDeleted)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(e => e.DeletedAt)
            .IsRequired(false);

        builder.Property(e => e.DeletedBy)
            .HasMaxLength(256);

        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}
