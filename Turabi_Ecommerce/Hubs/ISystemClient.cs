using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

namespace Turabi_Ecommerce.Hubs;

public interface ISystemClient
{
    const string Admins = "Admins";

    Task OrderCreated(OrderNotificationDto order);
    Task OrderUpdated(OrderNotificationDto order);
    Task NotificationCreated(NotificationDto notification);
    Task NotificationRead(NotificationReadState state);
    Task AccountDeactivated();
}
