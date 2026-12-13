using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Orders.MarkAsRead.Commands;
using Turabi_Ecommerce.Application.Features.Orders.Notifications;

namespace Turabi_Ecommerce.Application.Features.Orders.MarkAsRead.Handlers;

public sealed class MarkOrderReadCommandHandler(IApplicationDbContext db, IOrderNotificationService notifications)
    : IRequestHandler<MarkOrderReadCommand, bool>
{
    public async Task<bool> Handle(MarkOrderReadCommand request, CancellationToken cancellationToken)
    {
        var order = db.Orders.Where(o => o.Id == request.Id && !o.IsDeleted);
        var updated = await order.Where(o => !o.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(o => o.IsRead, true), cancellationToken);

        if (updated == 0)
            return await order.AnyAsync(cancellationToken);

        await notifications.OrderUpdatedAsync(request.Id, cancellationToken);
        return true;
    }
}
