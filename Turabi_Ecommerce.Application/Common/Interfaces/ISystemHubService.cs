using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface ISystemHubService
{
    Task OrderCreatedAsync(OrderNotificationDto order, CancellationToken cancellationToken);
    Task OrderUpdatedAsync(OrderNotificationDto order, CancellationToken cancellationToken);

    Task NotificationCreatedAsync(
        NotificationDto notification,
        int? recipientId,
        bool customerOnly,
        CancellationToken cancellationToken);
    Task NotificationReadAsync(
        int userId,
        NotificationReadState state,
        CancellationToken cancellationToken);
    Task AccountDeactivatedAsync(int accountId, CancellationToken cancellationToken);
}
