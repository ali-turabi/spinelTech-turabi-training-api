using Turabi_Ecommerce.Application.Common.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Notifications;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Services;

public sealed class NotificationService(
    IApplicationDbContext db,
    IPublisher publisher,
    ILogger<NotificationService> logger) : INotificationService
{
    // The caller saves this entity in the same transaction as its business operation.
    public Notification Add(Notification notification)
    {
        db.Notifications.Add(notification);
        return notification;
    }

    public Notification AddOrder(int orderId, string type, string title, string message, int? recipientId = null) => Add(new Notification
    {
        Title = $"{title} #{orderId}",
        Message = message,
        NotificationType = type,
        Category = "Orders",
        Severity = "Info",
        RelatedEntityType = "Order",
        RelatedEntityId = orderId,
        RecipientId = recipientId
    });

    public async Task<Notification?> AddCustomerOrderAsync(int orderId, int userId, string type,
        string title, string message, CancellationToken ct)
    {
        var isCustomer = await db.Users.AnyAsync(u => u.Id == userId && !u.IsDeleted &&
            u.Role == SystemLookupKeys.Customer, ct);
        return isCustomer ? AddOrder(orderId, type, title, message, userId) : null;
    }

    public async Task PublishAsync(NotificationEvent change, Notification notification)
    {
        try
        {
            await publisher.Publish(new NotificationBroadcastRequested(
                change,
                NotificationDto.From(notification),
                notification.RecipientId));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Notification {NotificationId} was saved but could not be broadcast", notification.Id);
        }
    }

    public async Task PublishReadAsync(int administratorId, NotificationReadState state)
    {
        try
        {
            await publisher.Publish(new NotificationReadBroadcastRequested(administratorId, state));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Saved notification read state could not be broadcast");
        }
    }
}
