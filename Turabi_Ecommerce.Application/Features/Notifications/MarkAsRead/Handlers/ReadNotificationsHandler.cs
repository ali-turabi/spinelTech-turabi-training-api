using Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Commands;
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Notifications.Services;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.MarkAsRead.Handlers;

public sealed class ReadNotificationsHandler(
    IApplicationDbContext db,
    ICurrentUserService current,
    INotificationService notifications)
    : IRequestHandler<ReadNotifications, DetailsResponseModel<NotificationReadState>>
{


    public async Task<DetailsResponseModel<NotificationReadState>> Handle(ReadNotifications request, CancellationToken ct)
    {
        var queries = new NotificationQueries(db, current);
        var adminId = queries.AdministratorId;
        NotificationReadState state;
        await using (var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            if (!await queries.Accessible(adminId).AnyAsync(n => n.Id == request.Id, ct))
                return new() { Success = false, Message = "Notification not found." };

            var unread = queries.Unread(adminId);
            var selected = unread.Where(n => n.Id == request.Id);
            var ids = await selected.Select(n => n.Id).ToListAsync(ct);
            db.NotificationReceipts.AddRange(ids.Select(id => new NotificationReceipt
            {
                NotificationId = id,
                AdministratorId = adminId,
                ReadAt = DateTime.UtcNow
            }));
            if (ids.Count > 0)
                await db.SaveChangesAsync(ct);

            state = new(request.Id, await unread.CountAsync(ct), null);
            await transaction.CommitAsync(ct);
        }
        await notifications.PublishReadAsync(adminId, state);
        return new() { Success = true, Data = state };
    }
}
