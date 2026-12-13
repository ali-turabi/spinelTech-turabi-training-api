using MediatR;
using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

namespace Turabi_Ecommerce.Application.Common.Notifications;

public sealed record NotificationBroadcastRequested(
    NotificationEvent Change,
    NotificationDto Notification,
    int? RecipientId) : INotification;

public sealed record NotificationReadBroadcastRequested(
    int AdministratorId,
    NotificationReadState State) : INotification;

public sealed record AccountDeactivatedBroadcastRequested(int AccountId) : INotification;

public sealed record SessionsRevokedBroadcastRequested(IReadOnlyList<Guid> SessionIds) : INotification;

public sealed record OrderBroadcastRequested(
    OrderNotificationDto Order,
    bool IsCreated) : INotification;
