using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Orders.MarkAsRead.Commands;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.MarkAsRead.Handlers;

public sealed class MarkOrderReadCommandHandler(
    IApplicationDbContext db,
    ISystemLookupService systemLookupService,
    ICurrentUserService currentUser,
    ISystemHubService systemHubService,
    ILogger<MarkOrderReadCommandHandler> logger)
    : IRequestHandler<MarkOrderReadCommand, bool>
{
    public async Task<bool> Handle(MarkOrderReadCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var updatedBy = currentUser.UserId?.ToString();
        var orderQuery = db.Orders.Where(o => o.Id == request.Id && !o.IsDeleted);
        var updated = await orderQuery.Where(o => !o.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(o => o.IsRead, true)
                .SetProperty(o => o.UpdatedAt, now)
                .SetProperty(o => o.UpdatedBy, updatedBy), cancellationToken);
        if (updated == 0)
            return await orderQuery.AnyAsync(cancellationToken);

        var order = await GetOrderNotificationAsync(db, systemLookupService, request.Id, cancellationToken, logger);
        if (order is not null)
        {
            try
            {
                await systemHubService.OrderUpdatedAsync(order, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Failed to send OrderUpdated for order {OrderId}", request.Id);
            }
        }

        return true;
    }

    private static async Task<OrderNotificationDto?> GetOrderNotificationAsync(
        IApplicationDbContext db,
        ISystemLookupService systemLookupService,
        int orderId,
        CancellationToken ct,
        ILogger logger)
    {
        try
        {
            var order = await db.Orders.AsNoTracking().Where(o => o.Id == orderId && !o.IsDeleted)
                .Select(o => new
                {
                    o.Id, o.UserId, o.OrderDate, o.TotalAmount, o.IsRead, o.Status,
                    Items = o.OrderItems.Where(i => !i.IsDeleted).OrderBy(i => i.Id)
                        .Select(i => new OrderNotificationItemDto
                        {
                            Id = i.Id, ProductId = i.ProductId, ProductName = i.Product.Name,
                            Quantity = i.Quantity, UnitPrice = i.UnitPrice, TotalPrice = i.Quantity * i.UnitPrice
                        }).ToList()
                }).FirstOrDefaultAsync(ct);
            if (order is null)
                return null;

            var statusNames = await systemLookupService.GetRequiredOrderStatusNamesAsync(new[] { order.Status }, ct);
            return new OrderNotificationDto
            {
                Id = order.Id, UserId = order.UserId, OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount, IsRead = order.IsRead,
                StatusId = order.Status, Status = statusNames[order.Status], Items = order.Items
            };
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogError(exception, "Failed to prepare notification for order {OrderId}", orderId);
            return null;
        }
    }
}
