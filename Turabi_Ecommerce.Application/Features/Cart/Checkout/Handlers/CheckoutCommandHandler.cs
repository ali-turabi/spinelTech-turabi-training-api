using Turabi_Ecommerce.Application.Common.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Cart.Checkout.Commands;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Application.Features.Orders.Notifications;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Cart.Checkout.Handlers;

public class CheckoutCommandHandler
    : IRequestHandler<CheckoutCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;
    private readonly IOrderNotificationService _orderNotificationService;
    private readonly INotificationService _notifications;

    public CheckoutCommandHandler(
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
        {
            return Fail("Your cart is empty.");
        }

        decimal totalAmount = 0;

        foreach (var item in cart.CartItems)
        {
            if (item.Product.IsDeleted)
            {
                return Fail(
                    $"Product {item.ProductId} is no longer available.");
            }

            if (item.Quantity <= 0 ||
                item.Product.StockQuantity < item.Quantity)
            {
                return Fail(
                    $"Insufficient stock for product {item.ProductId}.");
            }

            totalAmount += item.Quantity *
                           item.Product.SellingPrice;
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

        // Delete cart items, but keep the Cart itself.
        _context.CartItems.RemoveRange(cart.CartItems);

        await _context.SaveChangesAsync(cancellationToken);

        var notification = _notifications.AddOrder(order.Id, "NewOrder", "New order", "A customer completed checkout.");
        var customerNotice = await _notifications.AddCustomerOrderAsync(order.Id, order.UserId, "OrderPlaced", "Order placed", "We received your order.", cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await _notifications.PublishAsync(NotificationEvent.Created, notification);
        if (customerNotice is not null)
            await _notifications.PublishAsync(NotificationEvent.Created, customerNotice);
        await _orderNotificationService.OrderCreatedAsync(order.Id, cancellationToken);

        return new AbstractViewModel
        {
            EntityId = order.Id,
            Success = true,
            Message = "Checkout completed successfully."
        };
    }

    private static AbstractViewModel Fail(string message)
    {
        return new AbstractViewModel
        {
            Success = false,
            Message = message,
            Errors = new List<string> { message }
        };
    }
}
