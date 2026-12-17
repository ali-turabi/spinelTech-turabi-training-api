using Turabi_Ecommerce.Application.Common.Services;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Constants;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Cancel.Commands;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Orders.Cancel.Handlers;

public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;
    private readonly NotificationTemplates _templates;
    private readonly ISystemHubService _systemHubService;
    private readonly ILogger<CancelOrderCommandHandler> _logger;

    public CancelOrderCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ISystemLookupService systemLookupService,
        NotificationTemplates templates,
        ISystemHubService systemHubService,
        ILogger<CancelOrderCommandHandler> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _systemLookupService = systemLookupService;
        _templates = templates;
        _systemHubService = systemHubService;
        _logger = logger;
    }

    public async Task<AbstractViewModel> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated || !_currentUserService.UserId.HasValue)
            return Fail("User is not authenticated.");

        if (_currentUserService.IsAdmin)
            return Fail("Only customers can place or change their orders.");

        int userId = _currentUserService.UserId.Value;
        if (request.Id <= 0)
            return Fail("Invalid order ID.");

        int pendingStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(SystemLookupKeys.Pending, cancellationToken);
        int cancelledStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(SystemLookupKeys.Cancelled, cancellationToken);

        await using var transaction = await _context.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == request.Id && o.UserId == userId && !o.IsDeleted, cancellationToken);
        if (order is null)
            return Fail("Order not found.");
        if (order.Status != pendingStatus)
            return Fail("Only pending orders can be cancelled.");

        var productIds = order.OrderItems.Where(i => !i.IsDeleted)
            .Select(i => i.ProductId).Distinct().OrderBy(id => id).ToList();
        var products = await _context.Products.Where(p => productIds.Contains(p.Id))
            .OrderBy(p => p.Id).ToListAsync(cancellationToken);
        var productMap = products.ToDictionary(p => p.Id);

        foreach (var item in order.OrderItems.Where(i => !i.IsDeleted))
        {
            if (!productMap.TryGetValue(item.ProductId, out var product))
                return Fail($"Product {item.ProductId} was not found.");
            if (item.Quantity <= 0)
                return Fail("Invalid order item quantity.");

            long restoredQuantity = (long)product.StockQuantity + item.Quantity;
            if (restoredQuantity > int.MaxValue)
                return Fail("Stock quantity overflow.");
            product.StockQuantity = (int)restoredQuantity;
        }

        order.Status = cancelledStatus;
        order.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        var adminText = await _templates.ResolveAsync("ADMIN_ORDER_CANCELLED", cancellationToken, ("OrderId", order.Id));
        var customerText = await _templates.ResolveAsync("CUSTOMER_ORDER_CANCELLED", cancellationToken, ("OrderId", order.Id));
        var notification = AddOrderNotification(order.Id, "OrderCancelled", adminText.Title, adminText.Message);
        var customerNotice = await AddCustomerOrderNotificationAsync(
            order.Id, order.UserId, "OrderCancelled", customerText.Title, customerText.Message, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await BroadcastNotificationAsync(notification, cancellationToken);
        if (customerNotice is not null)
            await BroadcastNotificationAsync(customerNotice, cancellationToken);
        await BroadcastOrderAsync(order.Id, isCreated: false, cancellationToken);

        return new AbstractViewModel
        {
            EntityId = order.Id,
            Success = true,
            Message = "Order cancelled successfully."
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

    private static AbstractViewModel Fail(string message) => new()
    {
        Success = false,
        Message = message
    };
}
