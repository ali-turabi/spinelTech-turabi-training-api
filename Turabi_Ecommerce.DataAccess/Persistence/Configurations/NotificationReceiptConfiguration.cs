using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence.Configurations;

public class NotificationReceiptConfiguration : IEntityTypeConfiguration<NotificationReceipt>
{
    public void Configure(EntityTypeBuilder<NotificationReceipt> builder)
    {
        builder.ToTable("NotificationReceipts");
        builder.HasKey(r => new { r.AdministratorId, r.NotificationId });
        builder.HasOne<Notification>().WithMany(n => n.Receipts)
            .HasForeignKey(r => r.NotificationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.AdministratorId).OnDelete(DeleteBehavior.Restrict);
    }
}
