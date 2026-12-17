using Turabi_Ecommerce.Application.Common.Services;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Constants;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Cart.Checkout.Commands;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Cart.Checkout.Handlers;

public class CheckoutCommandHandler : IRequestHandler<CheckoutCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;
    private readonly NotificationTemplates _templates;
    private readonly ISystemHubService _systemHubService;
    private readonly ILogger<CheckoutCommandHandler> _logger;

    public CheckoutCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ISystemLookupService systemLookupService,
        NotificationTemplates templates,
        ISystemHubService systemHubService,
        ILogger<CheckoutCommandHandler> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _systemLookupService = systemLookupService;
        _templates = templates;
        _systemHubService = systemHubService;
        _logger = logger;
    }

    public async Task<AbstractViewModel> Handle(
        CheckoutCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            return Fail("User is not authenticated.");
        }

        if (_currentUserService.IsAdmin)
            return Fail("Only customers can place or change their orders.");

        int userId = _currentUserService.UserId.Value;
        int pendingStatus = await _systemLookupService
            .GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Pending, cancellationToken);

        await using var transaction =
            await _context.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var cart = await _context.Carts
            .Include(c => c.CartItems.Where(ci => !ci.IsDeleted))
            .ThenInclude(ci => ci.Product)
            .FirstOrDefaultAsync(
                c => c.UserId == userId && !c.IsDeleted,
                cancellationToken);

        if (cart == null || !cart.CartItems.Any())
            return Fail("Your cart is empty.");

        decimal totalAmount = 0;
        foreach (var item in cart.CartItems)
        {
            if (item.Product.IsDeleted)
                return Fail($"Product {item.ProductId} is no longer available.");

            if (item.Quantity <= 0 || item.Product.StockQuantity < item.Quantity)
                return Fail($"Insufficient stock for product {item.ProductId}.");

            totalAmount += item.Quantity * item.Product.SellingPrice;
        }

        var order = new Order
        {
            UserId = userId,
            OrderDate = DateTime.UtcNow,
            TotalAmount = totalAmount,
            Status = pendingStatus,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId.ToString()
        };

        foreach (var item in cart.CartItems)
        {
            order.OrderItems.Add(new OrderItem
            {
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.Product.SellingPrice,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId.ToString()
            });

            item.Product.StockQuantity -= item.Quantity;
            item.Product.UpdatedAt = DateTime.UtcNow;
            item.Product.UpdatedBy = userId.ToString();
        }

        _context.Orders.Add(order);
        _context.CartItems.RemoveRange(cart.CartItems);
        await _context.SaveChangesAsync(cancellationToken);

        var text = await _templates.ResolveAsync("ADMIN_NEW_ORDER", cancellationToken, ("OrderId", order.Id));
        var notification = new Notification
        {
            Title = text.Title,
            Message = text.Message,
            NotificationType = "NewOrder",
            Category = "Orders",
            Severity = "Info",
            RelatedEntityType = "Order",
            RelatedEntityId = order.Id
        };
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await BroadcastAdminNotificationAsync(notification, cancellationToken);
        await BroadcastOrderCreatedAsync(order.Id, cancellationToken);

        return new AbstractViewModel
        {
            EntityId = order.Id,
            Success = true,
            Message = "Checkout completed successfully."
        };
    }

    private async Task BroadcastAdminNotificationAsync(Notification notification, CancellationToken ct)
    {
        try
        {
            await _systemHubService.NotificationCreatedAsync(
                NotificationDto.From(notification),
                recipientId: null,
                customerOnly: false,
                ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Notification {NotificationId} was saved but could not be broadcast", notification.Id);
        }
    }

    private async Task BroadcastOrderCreatedAsync(int orderId, CancellationToken ct)
    {
        var order = await GetOrderNotificationAsync(orderId, ct);
        if (order is null)
            return;

        try
        {
            await _systemHubService.OrderCreatedAsync(order, ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(exception, "Failed to send OrderCreated for order {OrderId}", orderId);
        }
    }

    private async Task<OrderNotificationDto?> GetOrderNotificationAsync(int orderId, CancellationToken ct)
    {
        try
        {
            var order = await _context.Orders.AsNoTracking()
                .Where(o => o.Id == orderId && !o.IsDeleted)
                .Select(o => new
                {
                    o.Id,
                    o.UserId,
                    o.OrderDate,
                    o.TotalAmount,
                    o.IsRead,
                    o.Status,
                    Items = o.OrderItems.Where(i => !i.IsDeleted).OrderBy(i => i.Id)
                        .Select(i => new OrderNotificationItemDto
                        {
                            Id = i.Id,
                            ProductId = i.ProductId,
                            ProductName = i.Product.Name,
                            Quantity = i.Quantity,
                            UnitPrice = i.UnitPrice,
                            TotalPrice = i.Quantity * i.UnitPrice
                        }).ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (order is null)
                return null;

            var statusNames = await _systemLookupService
                .GetRequiredOrderStatusNamesAsync(new[] { order.Status }, ct);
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
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(exception, "Failed to prepare notification for order {OrderId}", orderId);
            return null;
        }
    }

    private static AbstractViewModel Fail(string message) => new()
    {
        Success = false,
        Message = message,
        Errors = new List<string> { message }
    };
}
