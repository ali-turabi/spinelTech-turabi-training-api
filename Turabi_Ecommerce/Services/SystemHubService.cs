using System.Globalization;
using Microsoft.AspNetCore.SignalR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;
using Turabi_Ecommerce.Hubs;

namespace Turabi_Ecommerce.Services;

public sealed class SystemHubService(
    IHubContext<SystemHub, ISystemClient> hubContext)
    : ISystemHubService
{
    public async Task OrderCreatedAsync(
    OrderNotificationDto order,
    CancellationToken cancellationToken)
    {
        await hubContext.Clients
            .Group(ISystemClient.Admins)
            .OrderCreated(order);
    }

    public async Task OrderUpdatedAsync(
        OrderNotificationDto order,
        CancellationToken cancellationToken)
    {
        await hubContext.Clients
            .Group(ISystemClient.Admins)
            .OrderUpdated(order);

        await hubContext.Clients
            .User(order.UserId.ToString(CultureInfo.InvariantCulture))
            .OrderUpdated(order);
    }

    public Task NotificationCreatedAsync(
        NotificationDto notification,
        int? recipientId,
        bool customerOnly,
        CancellationToken cancellationToken)
    {
        if (customerOnly && recipientId is null)
            return Task.CompletedTask;

        if (recipientId is null)
        {
            return hubContext.Clients
                .Group(ISystemClient.Admins)
                .NotificationCreated(notification);
        }

        return hubContext.Clients
            .User(recipientId.Value.ToString(CultureInfo.InvariantCulture))
            .NotificationCreated(notification);
    }

    public Task NotificationReadAsync(
        int userId,
        NotificationReadState state,
        CancellationToken cancellationToken)
    {
        return hubContext.Clients
            .User(userId.ToString(CultureInfo.InvariantCulture))
            .NotificationRead(state);
    }

    public Task AccountDeactivatedAsync(
        int accountId,
        CancellationToken cancellationToken)
    {
        return hubContext.Clients
            .User(accountId.ToString(CultureInfo.InvariantCulture))
            .AccountDeactivated();
    }
}