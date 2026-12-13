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

        // Find refresh token with its session
        var storedToken = await _context.RefreshTokens
            .Include(x => x.Session)
            .FirstOrDefaultAsync(
                x => x.TokenHash == tokenHash &&
                     x.UserId == currentUserId.Value,
                cancellationToken);

        if (storedToken is null ||
            storedToken.Session is null ||
            storedToken.Session.UserId != currentUserId.Value)
        {
            return new()
            {
                Success = false,
                Message = "Invalid refresh token."
            };
        }

        var session = storedToken.Session;

        if (!session.IsActive)
        {
            return new()
            {
                Success = false,
                Message = "Session already revoked."
            };
        }

        // Revoke the entire session
        session.RevokedAt = DateTime.UtcNow;

        // Revoke all active refresh tokens of this session
        var refreshTokens = await _context.RefreshTokens
            .Where(x => x.SessionId == session.Id &&
                        x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var token in refreshTokens)
        {
            token.RevokedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new()
        {
            Success = true,
            Message = "Logout successful."
        };
    }
}