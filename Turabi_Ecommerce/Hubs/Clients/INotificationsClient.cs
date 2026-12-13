using Turabi_Ecommerce.Application.Features.Notifications.Dtos;

namespace Turabi_Ecommerce.Hubs.Clients;

public interface INotificationsClient
{
    Task AccountDeactivated();
    Task SessionRevoked();
    Task NotificationCreated(NotificationDto notification);
    Task NotificationUpdated(NotificationDto notification);
    Task NotificationResolved(NotificationDto notification);
    Task NotificationRead(NotificationReadState state);
}
