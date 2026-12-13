using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Notifications;
using Turabi_Ecommerce.Application.Features.Account.SetCustomerActive.Commands;

namespace Turabi_Ecommerce.Application.Features.Account.SetCustomerActive.Handlers;

public sealed class SetCustomerActiveHandler(IApplicationDbContext context, IPublisher publisher)
    : IRequestHandler<SetCustomerActiveCommand, bool>
{
    public async Task<bool> Handle(SetCustomerActiveCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var updated = await context.Users
            .Where(user => user.Id == request.CustomerId && user.Role == "CUSTOMER" && !user.IsDeleted)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.IsActive, request.IsActive), cancellationToken);
        if (updated == 0) return false;

        if (!request.IsActive)
        {
            var now = DateTime.UtcNow;
            await context.UserSessions.Where(session => session.UserId == request.CustomerId && session.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAt, now), cancellationToken);
            await context.RefreshTokens.Where(token => token.UserId == request.CustomerId && token.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, now), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        if (!request.IsActive)
            await publisher.Publish(new AccountDeactivatedBroadcastRequested(request.CustomerId), cancellationToken);
        return true;
    }
}
