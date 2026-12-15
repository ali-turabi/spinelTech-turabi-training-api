using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Commands;
using Turabi_Ecommerce.Application.Features.Notifications.Services;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Handlers;

public sealed class ReadNotificationsHandler(
    IApplicationDbContext db,
    ICurrentUserService current,
    ISystemHubService systemHubService,
    ILogger<ReadNotificationsHandler> logger)
    : IRequestHandler<ReadNotifications, DetailsResponseModel<NotificationReadState>>
{
    public async Task<DetailsResponseModel<NotificationReadState>> Handle(ReadNotifications request, CancellationToken ct)
    {
        var queries = new NotificationQueries(db, current);
        var userId = queries.UserId;
        NotificationReadState state;
        List<int> ids;
        await using (var transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct))
        {
            if (!await db.TryAcquireNotificationReadLockAsync(userId, ct))
                return new() { Success = false, Message = "Notifications are already being marked as read." };

            var unread = queries.Unread(userId);
            ids = await unread.Select(n => n.Id).ToListAsync(ct);
            if (ids.Count > 0)
            {
                var readAt = DateTime.UtcNow;
                db.NotificationReceipts.AddRange(ids.Select(id => new NotificationReceipt
                {
                    NotificationId = id,
                    AdministratorId = userId,
                    ReadAt = readAt
                }));
                await db.SaveChangesAsync(ct);
            }

            state = new(await unread.CountAsync(ct));
            await transaction.CommitAsync(ct);
        }

        if (ids.Count > 0)
        {
            try
            {
                await systemHubService.NotificationReadAsync(userId, state, CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Saved notification read state could not be broadcast");
            }
        }

        return new() { Success = true, Data = state };
    }
}
