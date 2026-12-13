namespace Turabi_Ecommerce.Application.Features.Orders.Notifications;

public interface IOrderNotificationService
{
    Task OrderCreatedAsync(int orderId, CancellationToken cancellationToken = default);
    Task OrderUpdatedAsync(int orderId, CancellationToken cancellationToken = default);
}
