using Turabi_Ecommerce.Application.Common.Services;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Constants;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.UpdateStatus.Commands;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Orders.UpdateStatus.Handlers;

public class UpdateOrderStatusCommandHandler : IRequestHandler<UpdateOrderStatusCommand, UpdateOrderStatusResult>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;
    private readonly NotificationTemplates _templates;
    private readonly ISystemHubService _systemHubService;
    private readonly ILogger<UpdateOrderStatusCommandHandler> _logger;

    public UpdateOrderStatusCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ISystemLookupService systemLookupService,
        NotificationTemplates templates,
        ISystemHubService systemHubService,
        ILogger<UpdateOrderStatusCommandHandler> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _systemLookupService = systemLookupService;
        _templates = templates;
        _systemHubService = systemHubService;
        _logger = logger;
    }

    public async Task<UpdateOrderStatusResult> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated || !_currentUserService.UserId.HasValue)
            return Fail("User is not authenticated.");
        if (request.Id <= 0)
            return Fail("Invalid order ID.");
        if (!request.Status.HasValue)
            return Fail("Invalid order status.");

        var requestedStatus = await _systemLookupService
            .FindActiveOrderStatusByNumericValueAsync(request.Status.Value, cancellationToken);
        if (requestedStatus is null)
            return Fail("Invalid order status.");

        int adminUserId = _currentUserService.UserId.Value;
        await using var transaction = await _context.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var order = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == request.Id && !o.IsDeleted, cancellationToken);
        if (order is null)
            return Fail("Order not found.");

        int pendingStatus = await _systemLookupService.GetRequiredOrderStatusNumericValueAsync(SystemLookupKeys.Pending, cancellationToken);
        int confirmedStatus = await _systemLookupService.GetRequiredOrderStatusNumericValueAsync(SystemLookupKeys.Confirmed, cancellationToken);
        int shippedStatus = await _systemLookupService.GetRequiredOrderStatusNumericValueAsync(SystemLookupKeys.Shipped, cancellationToken);
        int deliveredStatus = await _systemLookupService.GetRequiredOrderStatusNumericValueAsync(SystemLookupKeys.Delivered, cancellationToken);
        int newStatus = requestedStatus.NumericValue!.Value;
        bool isValidTransition =
            (order.Status == pendingStatus && newStatus == confirmedStatus) ||
            (order.Status == confirmedStatus && newStatus == shippedStatus) ||
            (order.Status == shippedStatus && newStatus == deliveredStatus);
        if (!isValidTransition)
        {
            var statusNames = await _systemLookupService.GetRequiredOrderStatusNamesAsync(
                new[] { order.Status, newStatus }, cancellationToken);
            return Fail($"Cannot change order status from {statusNames[order.Status]} to {statusNames[newStatus]}.");
        }

        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;
        order.UpdatedBy = adminUserId.ToString();
        await _context.SaveChangesAsync(cancellationToken);

        var (adminText, customerText, toast) = await _templates.ResolveOrderStatusAsync(
            order.Id, requestedStatus.Name, cancellationToken);
        var notification = AddOrderNotification(order.Id, "OrderStatusChanged", adminText.Title, adminText.Message);
        var customerNotice = await AddCustomerOrderNotificationAsync(
            order.Id, order.UserId, "OrderStatusChanged", customerText.Title, customerText.Message, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await BroadcastNotificationAsync(notification, cancellationToken);
        if (customerNotice is not null)
            await BroadcastNotificationAsync(customerNotice, cancellationToken);
        await BroadcastOrderAsync(order.Id, isCreated: false, cancellationToken);

        return new UpdateOrderStatusResult
        {
            EntityId = order.Id,
            Success = true,
            Toast = toast,
            Message = toast?.Message ?? $"Order status updated to {requestedStatus.Name} successfully."
        };
    }

    private Notification AddOrderNotification(int orderId, string type, string title, string message, int? recipientId = null)
    {
        var notification = new Notification
        {
            Title = title, Message = message, NotificationType = type,
            Category = "Orders", Severity = "Info", RelatedEntityType = "Order",
            RelatedEntityId = orderId, RecipientId = recipientId
        };
        _context.Notifications.Add(notification);
        return notification;
    }

    private async Task<Notification?> AddCustomerOrderNotificationAsync(
        int orderId, int userId, string type, string title, string message, CancellationToken ct)
    {
        var isCustomer = await _context.Users.AnyAsync(
            user => user.Id == userId && !user.IsDeleted && user.Role == SystemLookupKeys.Customer, ct);
        return isCustomer ? AddOrderNotification(orderId, type, title, message, userId) : null;
    }

    private async Task BroadcastNotificationAsync(Notification notification, CancellationToken ct)
    {
        try
        {
            await _systemHubService.NotificationCreatedAsync(
                NotificationDto.From(notification),
                notification.RecipientId,
                customerOnly: notification.RecipientId.HasValue && notification.RelatedEntityType == "Order",
                ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Notification {NotificationId} was saved but could not be broadcast", notification.Id);
        }
    }

    private async Task BroadcastOrderAsync(int orderId, bool isCreated, CancellationToken ct)
    {
        var order = await GetOrderNotificationAsync(orderId, ct);
        if (order is null)
            return;
        try
        {
            if (isCreated)
                await _systemHubService.OrderCreatedAsync(order, ct);
            else
                await _systemHubService.OrderUpdatedAsync(order, ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(exception, "Failed to send {EventName} for order {OrderId}", isCreated ? "OrderCreated" : "OrderUpdated", orderId);
        }
    }

    private async Task<OrderNotificationDto?> GetOrderNotificationAsync(int orderId, CancellationToken ct)
    {
        try
        {
            var order = await _context.Orders.AsNoTracking().Where(o => o.Id == orderId && !o.IsDeleted)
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

            var statusNames = await _systemLookupService.GetRequiredOrderStatusNamesAsync(new[] { order.Status }, ct);
            return new OrderNotificationDto
            {
                Id = order.Id, UserId = order.UserId, OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount, IsRead = order.IsRead,
                StatusId = order.Status, Status = statusNames[order.Status], Items = order.Items
            };
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(exception, "Failed to prepare notification for order {OrderId}", orderId);
            return null;
        }
    }

    private static UpdateOrderStatusResult Fail(string message) => new()
    {
        Success = false,
        Message = message
    };
}
