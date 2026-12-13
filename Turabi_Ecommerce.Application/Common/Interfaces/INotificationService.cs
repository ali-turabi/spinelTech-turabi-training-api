using Turabi_Ecommerce.Application.Features.Notifications;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface INotificationService
{
    Notification Add(Notification notification);
    Notification AddOrder(int orderId, string type, string title, string message, int? recipientId = null);
    Task<Notification?> AddCustomerOrderAsync(int orderId, int userId, string type, string title, string message, CancellationToken ct);
    Task PublishAsync(NotificationEvent change, Notification notification);
    Task PublishReadAsync(int administratorId, NotificationReadState state);
}
