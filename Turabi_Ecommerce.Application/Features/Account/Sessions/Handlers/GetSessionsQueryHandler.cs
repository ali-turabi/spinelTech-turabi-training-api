using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Account.Sessions.Queries;

namespace Turabi_Ecommerce.Application.Features.Account.Sessions.Handlers;

public sealed class GetSessionsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetSessionsQuery, IReadOnlyList<SessionDto>>
{
    public async Task<IReadOnlyList<SessionDto>> Handle(GetSessionsQuery request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await db.UserSessions.AsNoTracking()
            .Where(s => s.UserId == request.UserId && !s.IsDeleted && s.RevokedAt == null &&
                s.RefreshTokens.Any(t => !t.IsDeleted && t.RevokedAt == null && t.ExpiresAt > now))
            .OrderByDescending(s => s.Id == request.CurrentId)
            .ThenByDescending(s => s.LastActivityAt ?? s.CreatedAt)
            .Select(s => new SessionDto(s.Id, DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc),
                DateTime.SpecifyKind(s.LastActivityAt ?? s.CreatedAt, DateTimeKind.Utc),
                DateTime.SpecifyKind(s.RefreshTokens.Where(t => !t.IsDeleted && t.RevokedAt == null)
                    .Max(t => t.ExpiresAt), DateTimeKind.Utc),
                s.Id == request.CurrentId, s.UserAgent))
            .ToListAsync(ct);
    }
}
