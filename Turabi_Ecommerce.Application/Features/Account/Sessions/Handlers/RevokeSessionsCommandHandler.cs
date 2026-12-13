using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Notifications;
using Turabi_Ecommerce.Application.Features.Account.Sessions.Commands;

namespace Turabi_Ecommerce.Application.Features.Account.Sessions.Handlers;

public sealed class RevokeSessionsCommandHandler(IApplicationDbContext db, IPublisher publisher)
    : IRequestHandler<RevokeSessionsCommand, IReadOnlyList<Guid>>
{
    public async Task<IReadOnlyList<Guid>> Handle(RevokeSessionsCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var sessions = db.UserSessions.Where(s => s.UserId == request.UserId && !s.IsDeleted && s.RevokedAt == null);
        if (request.TargetId is Guid targetId) sessions = sessions.Where(s => s.Id == targetId);
        if (request.KeepCurrent) sessions = sessions.Where(s => s.Id != request.CurrentId);

        var ids = await sessions.Select(s => s.Id).ToListAsync(ct);
        if (ids.Count == 0) return ids;

        await sessions.ExecuteUpdateAsync(update => update.SetProperty(s => s.RevokedAt, now), ct);
        await db.RefreshTokens.Where(t => ids.Contains(t.SessionId) && t.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.RevokedAt, now), ct);
        await transaction.CommitAsync(ct);
        await publisher.Publish(new SessionsRevokedBroadcastRequested(ids), ct);
        return ids;
    }
}

