using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.Dtos;

public record NotificationDto(int Id, string Title, string Message, string NotificationType, string Category,
    string Severity, int? RelatedEntityId, string? RelatedEntityType, DateTime CreatedAt,
    bool IsResolved, DateTime? ResolvedAt, DateTime? UpdatedAt, int? StockQuantity,
    int? LowStockThreshold, bool? IsRead = null)
{
    public static NotificationDto From(Notification n) => new(n.Id, n.Title, n.Message, n.NotificationType,
        n.Category, n.Severity, n.RelatedEntityId, n.RelatedEntityType, n.CreatedAt, n.IsResolved,
        n.ResolvedAt, n.UpdatedAt, n.StockQuantity, n.LowStockThreshold);
}
