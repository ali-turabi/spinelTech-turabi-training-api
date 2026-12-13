using Turabi_Ecommerce.Application.Common.Constants;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.UpdateStatus.Commands;

namespace Turabi_Ecommerce.Application.Features.Orders.UpdateStatus.Handlers;

public class UpdateOrderStatusCommandHandler
    : IRequestHandler<UpdateOrderStatusCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;
    private readonly IOrderNotificationService _orderNotificationService;
    private readonly INotificationService _notifications;

    public UpdateOrderStatusCommandHandler(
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
        UpdateOrderStatusCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Check authenticated user
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            return Fail("User is not authenticated.");
        }

        if (request.Id <= 0)
            return Fail("Invalid order ID.");

        if (!request.Status.HasValue)
            return Fail("Invalid order status.");

        var requestedStatus = await _systemLookupService
            .FindActiveOrderStatusByNumericValueAsync(
                request.Status.Value, cancellationToken);

        if (requestedStatus is null)
            return Fail("Invalid order status.");

        int adminUserId = _currentUserService.UserId.Value;

        // 2. Start transaction
        await using var transaction =
            await _context.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 3. Find order
        var order = await _context.Orders
            .FirstOrDefaultAsync(
                o => o.Id == request.Id && !o.IsDeleted,
                cancellationToken);

        if (order == null)
            return Fail("Order not found.");

        int pendingStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Pending, cancellationToken);
        int confirmedStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Confirmed, cancellationToken);
        int shippedStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Shipped, cancellationToken);
        int deliveredStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Delivered, cancellationToken);
        int newStatus = requestedStatus.NumericValue!.Value;

        // 4. Validate allowed status transitions
        bool isValidTransition =
            (order.Status == pendingStatus &&
             newStatus == confirmedStatus)
            ||
            (order.Status == confirmedStatus &&
             newStatus == shippedStatus)
            ||
            (order.Status == shippedStatus &&
             newStatus == deliveredStatus);

        if (!isValidTransition)
        {
            var statusNames = await _systemLookupService
                .GetRequiredOrderStatusNamesAsync(
                    new[] { order.Status, newStatus }, cancellationToken);

            return Fail(
                $"Cannot change order status from " +
                $"{statusNames[order.Status]} to {statusNames[newStatus]}.");
        }

        // 5. Update order
        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = adminUserId.ToString();

        // 6. Save changes
        await _context.SaveChangesAsync(cancellationToken);

        // 7. Commit transaction
        var notification = _notifications.AddOrder(order.Id, "OrderStatusChanged", "Order status changed", $"Status changed to {requestedStatus.Name}.");
        var customerNotice = await _notifications.AddCustomerOrderAsync(order.Id, order.UserId, "OrderStatusChanged", "Order status changed", $"Your order is now {requestedStatus.Name}.", cancellationToken);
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
            Message = $"Order status updated to {requestedStatus.Name} successfully."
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
