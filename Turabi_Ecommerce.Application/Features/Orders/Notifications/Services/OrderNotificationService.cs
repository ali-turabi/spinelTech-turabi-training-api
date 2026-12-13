using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.Notifications.Services;

public sealed class OrderNotificationService(
    IApplicationDbContext context,
    ISystemLookupService systemLookupService,
    IPublisher publisher,
    ILogger<OrderNotificationService> logger) : IOrderNotificationService
{
    public Task OrderCreatedAsync(int orderId, CancellationToken cancellationToken = default) =>
        PublishOrderAsync(orderId, isCreated: true, cancellationToken);

    public Task OrderUpdatedAsync(int orderId, CancellationToken cancellationToken = default) =>
        PublishOrderAsync(orderId, isCreated: false, cancellationToken);

    private async Task PublishOrderAsync(int orderId, bool isCreated, CancellationToken cancellationToken)
    {
        var order = await GetOrderNotificationAsync(orderId, cancellationToken);
        if (order is null)
            return;

        try
        {
            await publisher.Publish(new OrderBroadcastRequested(order, isCreated), cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to send {EventName} for order {OrderId}", isCreated ? "OrderCreated" : "OrderUpdated", orderId);
        }
    }

    private async Task<OrderNotificationDto?> GetOrderNotificationAsync(
        int orderId,
        CancellationToken cancellationToken)
    {
        try
        {
            var order = await context.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId && !o.IsDeleted)
                .Select(o => new
                {
                    o.Id,
                    o.UserId,
                    o.OrderDate,
                    o.TotalAmount,
                    o.IsRead,
                    o.Status,
                    Items = o.OrderItems
                        .Where(i => !i.IsDeleted)
                        .OrderBy(i => i.Id)
                        .Select(i => new OrderNotificationItemDto
                        {
                            Id = i.Id,
                            ProductId = i.ProductId,
                            ProductName = i.Product.Name,
                            Quantity = i.Quantity,
                            UnitPrice = i.UnitPrice,
                            TotalPrice = i.Quantity * i.UnitPrice
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (order is null)
                return null;

            var statusNames = await systemLookupService
                .GetRequiredOrderStatusNamesAsync(new[] { order.Status }, cancellationToken);

            return new OrderNotificationDto
            {
                Id = order.Id,
                UserId = order.UserId,
                OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount,
                IsRead = order.IsRead,
                StatusId = order.Status,
                Status = statusNames[order.Status],
                Items = order.Items
            };
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to prepare notification for order {OrderId}",
                orderId);
            return null;
        }
    }
}
