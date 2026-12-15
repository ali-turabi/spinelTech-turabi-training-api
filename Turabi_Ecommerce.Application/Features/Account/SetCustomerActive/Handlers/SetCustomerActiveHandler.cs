using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Account.SetCustomerActive.Commands;

namespace Turabi_Ecommerce.Application.Features.Account.SetCustomerActive.Handlers;

public sealed class SetCustomerActiveHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser,
    ISystemHubService systemHubService,
    ILogger<SetCustomerActiveHandler> logger)
    : IRequestHandler<SetCustomerActiveCommand, bool>
{
    public async Task<bool> Handle(SetCustomerActiveCommand request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var updatedBy = currentUser.UserId?.ToString();
        await using var transaction = await context.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var updated = await context.Users
            .Where(user => user.Id == request.CustomerId && user.Role == "CUSTOMER" && !user.IsDeleted)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(user => user.IsActive, request.IsActive)
                .SetProperty(user => user.UpdatedAt, now)
                .SetProperty(user => user.UpdatedBy, updatedBy), cancellationToken);
        if (updated == 0) return false;

        if (!request.IsActive)
        {
            await context.RefreshTokens.Where(token => token.UserId == request.CustomerId && token.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(token => token.RevokedAt, now)
                    .SetProperty(token => token.UpdatedAt, now)
                    .SetProperty(token => token.UpdatedBy, updatedBy), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        if (!request.IsActive)
        {
            try
            {
                await systemHubService.AccountDeactivatedAsync(request.CustomerId, CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not broadcast deactivation for account {AccountId}.", request.CustomerId);
            }
        }

        return true;
    }
}
