using Turabi_Ecommerce.Application.Common.Constants;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.Cancel.Commands;
using Turabi_Ecommerce.Application.Features.Orders.Notifications;

namespace Turabi_Ecommerce.Application.Features.Orders.Cancel.Handlers;

public class CancelOrderCommandHandler
    : IRequestHandler<CancelOrderCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;
    private readonly IOrderNotificationService _orderNotificationService;
    private readonly INotificationService _notifications;

    public CancelOrderCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ISystemLookupService systemLookupService,
        IOrderNotificationService orderNotificationService,
        INotificationService notifications)
    {
        _context = context;
        _currentUserService = currentUserService;
        _systemLookupService = systemLookupService;
        _orderNotificationService = orderNotificationService;
        _notifications = notifications;
    }
    public async Task<AbstractViewModel> Handle(
        CancelOrderCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate current user
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            return Fail("User is not authenticated.");
        }

        if (_currentUserService.IsAdmin)
            return Fail("Only customers can place or change their orders.");

        int userId = _currentUserService.UserId.Value;

        if (request.Id <= 0)
        {
            return Fail("Invalid order ID.");
        }

        int pendingStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Pending, cancellationToken);
        int cancelledStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Cancelled, cancellationToken);

        // 2. Start transaction
        await using var transaction =
            await _context.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 3. Get the order
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(
                o => o.Id == request.Id &&
                     o.UserId == userId &&
                     !o.IsDeleted,
                cancellationToken);

        if (order == null)
        {
            return Fail("Order not found.");
        }

        // 4. Only pending orders can be cancelled
        if (order.Status != pendingStatus)
        {
            return Fail("Only pending orders can be cancelled.");
        }

        // 5. Load products used in the order
        var productIds = order.OrderItems
            .Where(i => !i.IsDeleted)
            .Select(i => i.ProductId)
            .Distinct()
            .OrderBy(id => id)
            .ToList();

        var products = await _context.Products
            .Where(p => productIds.Contains(p.Id))
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var productMap = products.ToDictionary(p => p.Id);

        // 6. Restore stock quantities
        foreach (var item in order.OrderItems.Where(i => !i.IsDeleted))
        {
            if (!productMap.TryGetValue(
                item.ProductId, out var product))
            {
                return Fail(
                    $"Product {item.ProductId} was not found.");
            }

            if (item.Quantity <= 0)
            {
                return Fail("Invalid order item quantity.");
            }

            long restoredQuantity =
                (long)product.StockQuantity + item.Quantity;

            if (restoredQuantity > int.MaxValue)
            {
                return Fail("Stock quantity overflow.");
            }

            product.StockQuantity = (int)restoredQuantity;
        }

        // 7. Change order status
        order.Status = cancelledStatus;
        order.UpdatedAt = DateTime.UtcNow;

        // 8. Save changes
        await _context.SaveChangesAsync(cancellationToken);

        // 9. Commit transaction
        var notification = _notifications.AddOrder(order.Id, "OrderCancelled", "Order cancelled", "The customer cancelled the order.");
        var customerNotice = await _notifications.AddCustomerOrderAsync(order.Id, order.UserId, "OrderCancelled", "Order cancelled", "Your order was cancelled.", cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await _notifications.PublishAsync(NotificationEvent.Created, notification);
        if (customerNotice is not null)
            await _notifications.PublishAsync(NotificationEvent.Created, customerNotice);
        await _orderNotificationService.OrderUpdatedAsync(order.Id, cancellationToken);

        return new AbstractViewModel
        {
            EntityId = order.Id,
            Success = true,
            Message = "Order cancelled successfully."
        };
    }

    private static AbstractViewModel Fail(string message)
    {
        return new AbstractViewModel
        {
            Success = false,
            Message = message
        };
    }
}
