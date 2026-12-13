using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Constants;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Hubs;

namespace Turabi_Ecommerce.Services;

internal static class AuthorizedSessionGroupResolver
{
    public static async Task<string[]> GetAuthorizedSessionGroupsAsync(
        IApplicationDbContext db,
        int? recipientId = null,
        bool customerOnly = false)
    {
        var now = DateTime.UtcNow;
        var sessions = await db.UserSessions.AsNoTracking()
            .Where(s => (recipientId == null || s.UserId == recipientId) &&
                s.RefreshTokens.Any(t => !t.IsDeleted && t.RevokedAt == null && t.ExpiresAt > now) &&
                s.RevokedAt == null && !s.IsDeleted &&
                !s.User.IsDeleted && s.User.IsActive &&
                ((!customerOnly && s.User.Role == SystemLookupKeys.Admin) ||
                    (recipientId != null && s.User.Role == SystemLookupKeys.Customer)) &&
                db.SystemLookups.Any(l => l.Type == SystemLookupKeys.UserRoleType &&
                    l.Code == s.User.Role && l.IsActive && !l.IsDeleted &&
                    ((l.Code == SystemLookupKeys.Admin && l.NumericValue == 2) ||
                     (l.Code == SystemLookupKeys.Customer && l.NumericValue == 1))))
            .Select(s => new { s.Id, s.User.Role })
            .ToListAsync();

        return sessions
            .Select(session => NotificationsHub.ProtectedSessionGroupName(session.Id, session.Role))
            .ToArray();
    }
}
