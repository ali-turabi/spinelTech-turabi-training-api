using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Inventory.Check.Commands;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Inventory.Check.Handlers;

public sealed class CheckInventoryHandler(IApplicationDbContext db, INotificationService notifications)
    : IRequestHandler<CheckInventory>
{
    public async Task Handle(CheckInventory request, CancellationToken ct)
    {
        var events = new List<(NotificationEvent Change, Notification Alert)>();
        await using (var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            if (!await db.TryAcquireInventoryCheckLockAsync(ct))
                return;

            var activeQuery = db.Notifications.Where(n => n.IsActiveStockAlert && !n.IsResolved && !n.IsDeleted);
            var active = await activeQuery.ToDictionaryAsync(n => n.RelatedEntityId!.Value, ct);
            var products = await db.Products.AsNoTracking()
                .Where(p => activeQuery.Any(n => n.RelatedEntityId == p.Id) ||
                    (!p.IsDeleted && p.StockQuantity <= p.LowStockThreshold))
                .Select(p => new { p.Id, p.Name, p.StockQuantity, p.LowStockThreshold, p.IsDeleted })
                .ToListAsync(ct);

            foreach (var product in products)
            {
                active.TryGetValue(product.Id, out var alert);
                if (product.IsDeleted || product.StockQuantity > product.LowStockThreshold)
                {
                    if (alert is null)
                        continue;

                    alert.IsResolved = true;
                    alert.ResolvedAt = DateTime.UtcNow;
                    alert.StockQuantity = product.StockQuantity;
                    alert.LowStockThreshold = product.LowStockThreshold;
                    alert.Message = product.IsDeleted ? "Product was removed." : $"{product.Name} is back in stock.";
                    events.Add((NotificationEvent.Resolved, alert));
                    if (!product.IsDeleted)
                    {
                        var restored = notifications.Add(new Notification
                        {
                            Title = "Stock restored",
                            Message = alert.Message,
                            Category = "Inventory",
                            Severity = "Info",
                            NotificationType = "StockRestored",
                            RelatedEntityType = "Product",
                            RelatedEntityId = product.Id,
                            StockQuantity = product.StockQuantity,
                            LowStockThreshold = product.LowStockThreshold,
                            IsResolved = true,
                            ResolvedAt = alert.ResolvedAt
                        });
                        events.Add((NotificationEvent.Created, restored));
                    }
                    continue;
                }

                var empty = product.StockQuantity == 0;
                var type = empty ? "OutOfStock" : "LowStock";
                var title = empty ? "Out of stock" : "Low stock";
                var message = empty ? $"{product.Name} is out of stock." :
                    $"{product.Name} has only {product.StockQuantity} units remaining.";
                if (alert is null)
                {
                    alert = notifications.Add(new Notification
                    {
                        Title = title,
                        Message = message,
                        NotificationType = type,
                        Category = "Inventory",
                        Severity = empty ? "Critical" : "Warning",
                        RelatedEntityType = "Product",
                        RelatedEntityId = product.Id,
                        StockQuantity = product.StockQuantity,
                        LowStockThreshold = product.LowStockThreshold,
                        IsActiveStockAlert = true
                    });
                    events.Add((NotificationEvent.Created, alert));
                }
                else if (alert.StockQuantity != product.StockQuantity ||
                    alert.LowStockThreshold != product.LowStockThreshold || alert.Message != message)
                {
                    alert.StockQuantity = product.StockQuantity;
                    alert.LowStockThreshold = product.LowStockThreshold;
                    alert.NotificationType = type;
                    alert.Title = title;
                    alert.Severity = empty ? "Critical" : "Warning";
                    alert.Message = message;
                    events.Add((NotificationEvent.Updated, alert));
                }
            }

            if (events.Count > 0)
                await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        foreach (var (change, alert) in events)
            await notifications.PublishAsync(change, alert);
    }
}
