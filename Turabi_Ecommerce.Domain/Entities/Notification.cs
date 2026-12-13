using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class Notification : BaseEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string NotificationType { get; set; } = "";
    public string Category { get; set; } = "";
    public string Severity { get; set; } = "";
    public int? RelatedEntityId { get; set; }
    public string? RelatedEntityType { get; set; }
    public int? RecipientId { get; set; }
    public int? StockQuantity { get; set; }
    public int? LowStockThreshold { get; set; }
    public bool IsActiveStockAlert { get; set; }
    public bool IsResolved { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public ICollection<NotificationReceipt> Receipts { get; set; } = [];
}
