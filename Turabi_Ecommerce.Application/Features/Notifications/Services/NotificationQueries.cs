using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using System.Data;
using System.Linq.Expressions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.Services;

internal sealed class NotificationQueries(IApplicationDbContext db, ICurrentUserService current)
{
    internal int AdministratorId => current.UserId ?? throw new InvalidOperationException("Missing administrator identity.");
    internal IQueryable<Notification> Accessible(int id) =>
        db.Notifications.Where(n => !n.IsDeleted &&
            ((n.RecipientId == id && (!current.IsAdmin || n.RelatedEntityType != "Order")) ||
             (current.IsAdmin && n.RecipientId == null)));

    internal static Expression<Func<Notification, NotificationDto>> Project(int adminId) =>
        n => new NotificationDto(n.Id, n.Title, n.Message, n.NotificationType, n.Category, n.Severity,
            n.RelatedEntityId, n.RelatedEntityType, n.CreatedAt, n.IsResolved, n.ResolvedAt, n.UpdatedAt,
            n.StockQuantity, n.LowStockThreshold, n.Receipts.Any(r => r.AdministratorId == adminId));

    internal IQueryable<Notification> Unread(int adminId) =>
        Accessible(adminId).Where(n => !n.Receipts.Any(r => r.AdministratorId == adminId));
}
