using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.Property(n => n.Title).HasMaxLength(160);
        builder.Property(n => n.Message).HasMaxLength(400);
        builder.Property(n => n.NotificationType).HasMaxLength(50);
        builder.Property(n => n.Category).HasMaxLength(30);
        builder.Property(n => n.Severity).HasMaxLength(30);
        builder.Property(n => n.RelatedEntityType).HasMaxLength(30);
        builder.HasIndex(n => n.RelatedEntityId).HasFilter("[IsActiveStockAlert] = 1 AND [IsResolved] = 0 AND [IsDeleted] = 0").IsUnique();
        builder.HasIndex(n => new { n.NotificationType, n.RelatedEntityId })
            .HasFilter("[NotificationType] = 'NewOrder' AND [RelatedEntityId] IS NOT NULL").IsUnique();
        builder.HasIndex(n => new { n.RecipientId, n.IsDeleted, n.CreatedAt, n.Id });
        builder.HasOne<User>().WithMany().HasForeignKey(n => n.RecipientId).OnDelete(DeleteBehavior.Restrict);
    }
}
