using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Notifications;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Hubs;
using Turabi_Ecommerce.Hubs.Clients;

namespace Turabi_Ecommerce.Services;

public sealed class SignalRRealtimeEventHandler(
    IHubContext<NotificationsHub, INotificationsClient> notificationsHub,
    IHubContext<OrdersHub, IOrdersClient> ordersHub,
    IApplicationDbContext db,
    ILogger<SignalRRealtimeEventHandler> logger) :
    INotificationHandler<NotificationBroadcastRequested>,
    INotificationHandler<NotificationReadBroadcastRequested>,
    INotificationHandler<AccountDeactivatedBroadcastRequested>,
    INotificationHandler<SessionsRevokedBroadcastRequested>,
    INotificationHandler<OrderBroadcastRequested>
{
    public async Task Handle(NotificationBroadcastRequested request, CancellationToken cancellationToken)
    {
        try
        {
            var groups = await AuthorizedSessionGroupResolver.GetAuthorizedSessionGroupsAsync(
                db,
                request.RecipientId,
                customerOnly: request.RecipientId.HasValue && request.Notification.RelatedEntityType == "Order");
            if (groups.Length == 0)
                return;

            var clients = notificationsHub.Clients.Groups(groups);
            await (request.Change switch
            {
                NotificationEvent.Created => clients.NotificationCreated(request.Notification),
                NotificationEvent.Updated => clients.NotificationUpdated(request.Notification),
                NotificationEvent.Resolved => clients.NotificationResolved(request.Notification),
                _ => throw new ArgumentOutOfRangeException(nameof(request.Change))
            });
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Notification {NotificationId} was saved but could not be broadcast", request.Notification.Id);
        }
    }

    public async Task Handle(NotificationReadBroadcastRequested request, CancellationToken cancellationToken)
    {
        try
        {
            var groups = await AuthorizedSessionGroupResolver.GetAuthorizedSessionGroupsAsync(db, request.AdministratorId);
            if (groups.Length > 0)
                await notificationsHub.Clients.Groups(groups).NotificationRead(request.State);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Saved notification read state could not be broadcast");
        }
    }

    public async Task Handle(AccountDeactivatedBroadcastRequested request, CancellationToken cancellationToken)
    {
        try
        {
            var sessions = await db.UserSessions.AsNoTracking()
                .Where(session => session.UserId == request.AccountId)
                .Select(session => session.Id)
                .ToListAsync(cancellationToken);
            var groups = sessions.Select(NotificationsHub.SessionGroupName).ToArray();
            await notificationsHub.Clients.Groups(groups).AccountDeactivated();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not broadcast deactivation for account {AccountId}.", request.AccountId);
        }
    }

    public async Task Handle(SessionsRevokedBroadcastRequested request, CancellationToken cancellationToken)
    {
        try
        {
            var groups = request.SessionIds.Select(NotificationsHub.SessionGroupName).ToArray();
            await notificationsHub.Clients.Groups(groups).SessionRevoked();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not broadcast session revocation.");
        }
    }

    public async Task Handle(OrderBroadcastRequested request, CancellationToken cancellationToken)
    {
        try
        {
            var groups = await AuthorizedSessionGroupResolver.GetAuthorizedSessionGroupsAsync(db);
            if (groups.Length == 0)
                return;

            var clients = ordersHub.Clients.Groups(groups);
            if (request.IsCreated)
                await clients.OrderCreated(request.Order);
            else
                await clients.OrderUpdated(request.Order);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to send {EventName} for order {OrderId}", request.IsCreated ? "OrderCreated" : "OrderUpdated", request.Order.Id);
        }
    }
}
