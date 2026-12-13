using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Settings;
using Turabi_Ecommerce.Application.Features.Account.Login.Commands;
using Turabi_Ecommerce.Application.Features.Account.RefreshToken.Commands;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Account.RefreshToken.Handlers;

public class RefreshTokenCommandHandler
    : IRequestHandler<RefreshTokenCommand, DetailsResponseModel<LoginDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenCommandHandler(
        IApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<DetailsResponseModel<LoginDto>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return InvalidToken("Refresh token is required.");

        var tokenHash = _jwtTokenService.HashRefreshToken(
            request.RefreshToken);

        // Load token and its session
        var storedToken = await _context.RefreshTokens
            .Include(x => x.Session)
            .FirstOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
            return InvalidToken("Invalid or expired refresh token.");

        // Check session status
        var session = storedToken.Session;

        if (session is null || !session.IsActive)
            return InvalidToken("Session has been revoked.");

        // Find the user
        var user = await _context.Users
            .FirstOrDefaultAsync(
                x => x.Id == storedToken.UserId &&
                     !x.IsDeleted && x.IsActive,
                cancellationToken);

        if (user is null || session.UserId != user.Id)
            return InvalidToken("Invalid refresh token.");

        await using var transaction = await _context.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var now = DateTime.UtcNow;
        var activeSession = await _context.UserSessions
            .Where(x => x.Id == session.Id && !x.IsDeleted && x.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.LastActivityAt, now), cancellationToken);
        if (activeSession == 0)
            return InvalidToken("Session has been revoked.");

        var rotated = await _context.RefreshTokens
            .Where(x => x.Id == storedToken.Id && !x.IsDeleted && x.RevokedAt == null && x.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAt, now), cancellationToken);
        if (rotated == 0)
            return InvalidToken("Invalid or expired refresh token.");

        // Generate new access token using SAME session ID
        var newAccessToken = await _jwtTokenService.GenerateAccessTokenAsync(
            user, session.Id, cancellationToken);

        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

        // Store new refresh token in SAME session
        _context.RefreshTokens.Add(new Turabi_Ecommerce.Domain.Entities.RefreshToken
        {
            UserId = user.Id,
            SessionId = session.Id,
            TokenHash = _jwtTokenService.HashRefreshToken(
                newRefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(
                _jwtSettings.RefreshTokenDays)
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new()
        {
            Success = true,
            Message = "Tokens refreshed successfully.",
            Data = new LoginDto
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken
            }
        };
    }

    private static DetailsResponseModel<LoginDto> InvalidToken(
        string message)
    {
        return new()
        {
            Success = false,
            Message = message
        };
    }
}