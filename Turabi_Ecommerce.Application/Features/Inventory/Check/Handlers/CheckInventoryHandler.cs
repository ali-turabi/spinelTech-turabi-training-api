using Turabi_Ecommerce.Application.Common.Services;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Inventory.Check.Commands;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Inventory.Check.Handlers;

public sealed class CheckInventoryHandler(
    IApplicationDbContext db,
    NotificationTemplates templates,
    ISystemHubService systemHubService,
    ILogger<CheckInventoryHandler> logger)
    : IRequestHandler<CheckInventory>
{
    public async Task Handle(CheckInventory request, CancellationToken ct)
    {
        var created = new List<Notification>();
        await using (var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            if (!await db.TryAcquireInventoryCheckLockAsync(ct))
                return;

            var unresolvedQuery = db.Notifications.Where(n => !n.IsResolved && !n.IsDeleted &&
                n.RelatedEntityType == "Product" && n.RelatedEntityId.HasValue &&
                (n.NotificationType == "LowStock" || n.NotificationType == "OutOfStock"));
            var unresolved = (await unresolvedQuery.ToListAsync(ct)).ToLookup(n => n.RelatedEntityId!.Value);
            var products = await db.Products.AsNoTracking()
                .Where(p => unresolvedQuery.Any(n => n.RelatedEntityId == p.Id) ||
                    (!p.IsDeleted && p.StockQuantity <= p.LowStockThreshold))
                .Select(p => new { p.Id, p.Name, p.StockQuantity, p.LowStockThreshold, p.IsDeleted })
                .ToListAsync(ct);

            var retiredAlert = false;
            var resolvedAlerts = false;
            foreach (var product in products)
            {
                var alerts = unresolved[product.Id];
                if (product.IsDeleted || product.StockQuantity > product.LowStockThreshold)
                {
                    if (!alerts.Any())
                        continue;

                    var resolvedAt = DateTime.UtcNow;
                    foreach (var alert in alerts)
                    {
                        alert.IsActiveStockAlert = false;
                        alert.IsResolved = true;
                        alert.ResolvedAt = resolvedAt;
                        resolvedAlerts = true;
                    }

                    if (!product.IsDeleted)
                    {
                        var restored = await templates.ResolveAsync("STOCK_RESTORED", ct, ("ProductName", product.Name));
                        created.Add(new Notification
                        {
                            Title = restored.Title,
                            Message = restored.Message,
                            Category = "Inventory",
                            Severity = "Info",
                            NotificationType = "StockRestored",
                            RelatedEntityType = "Product",
                            RelatedEntityId = product.Id,
                            StockQuantity = product.StockQuantity,
                            LowStockThreshold = product.LowStockThreshold,
                            IsResolved = true,
                            ResolvedAt = resolvedAt
                        });
                    }
                    continue;
                }

                var current = alerts.SingleOrDefault(alert => alert.IsActiveStockAlert);
                var empty = product.StockQuantity == 0;
                var text = await templates.ResolveAsync(empty ? "STOCK_EMPTY" : "STOCK_LOW", ct,
                    ("ProductName", product.Name), ("Quantity", product.StockQuantity));
                if (current is not null)
                {
                    if (current.StockQuantity == product.StockQuantity &&
                        current.LowStockThreshold == product.LowStockThreshold)
                        continue;

                    current.IsActiveStockAlert = false;
                    retiredAlert = true;
                }

                created.Add(new Notification
                {
                    Title = text.Title,
                    Message = text.Message,
                    NotificationType = empty ? "OutOfStock" : "LowStock",
                    Category = "Inventory",
                    Severity = empty ? "Critical" : "Warning",
                    RelatedEntityType = "Product",
                    RelatedEntityId = product.Id,
                    StockQuantity = product.StockQuantity,
                    LowStockThreshold = product.LowStockThreshold,
                    IsActiveStockAlert = true
                });
            }

            // Release the unique active-alert slot before inserting its replacement.
            if (retiredAlert)
                await db.SaveChangesAsync(ct);

            db.Notifications.AddRange(created);
            if (created.Count > 0 || resolvedAlerts)
                await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        foreach (var alert in created)
            await BroadcastCreatedAsync(alert, ct);
    }

    private async Task BroadcastCreatedAsync(Notification alert, CancellationToken ct)
    {
        try
        {
            await systemHubService.NotificationCreatedAsync(
                NotificationDto.From(alert), recipientId: null, customerOnly: false, ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Notification {NotificationId} was saved but could not be broadcast", alert.Id);
        }
    }
}
