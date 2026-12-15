using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Logout.Commands;

namespace Turabi_Ecommerce.Application.Features.Account.Logout.Handlers;

public class LogoutCommandHandler
    : IRequestHandler<LogoutCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUserService _currentUserService;

    public LogoutCommandHandler(
        IApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _currentUserService = currentUserService;
    }

    public async Task<AbstractViewModel> Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return new()
            {
                Success = false,
                Message = "Refresh token is required."
            };
        }

        var currentUserId = _currentUserService.UserId;

        if (currentUserId is null)
        {
            return new()
            {
                Success = false,
                Message = "Authentication is required."
            };
        }

        var tokenHash = _jwtTokenService.HashRefreshToken(
            request.RefreshToken);

        var now = DateTime.UtcNow;
        var updatedBy = currentUserId.Value.ToString();
        var tokens = _context.RefreshTokens.Where(token =>
            token.TokenHash == tokenHash && token.UserId == currentUserId.Value && !token.IsDeleted);
        var revoked = await tokens.Where(token => token.RevokedAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.UpdatedAt, now)
                .SetProperty(token => token.UpdatedBy, updatedBy), cancellationToken);

        if (revoked == 0 && !await tokens.AnyAsync(cancellationToken))
            return new() { Success = false, Message = "Invalid refresh token." };

        return new()
        {
            Success = true,
            Message = "Logout successful."
        };
    }
}