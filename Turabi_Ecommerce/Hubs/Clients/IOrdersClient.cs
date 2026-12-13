using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

namespace Turabi_Ecommerce.Hubs.Clients;

public interface IOrdersClient
{
    Task OrderCreated(OrderNotificationDto order);
    Task OrderUpdated(OrderNotificationDto order);
}
