using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Settings;
using Turabi_Ecommerce.Application.Features.Account.RefreshToken.Commands;
using Turabi_Ecommerce.Application.Features.Account.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.RefreshToken.Handlers;

public class RefreshTokenCommandHandler
    : IRequestHandler<RefreshTokenCommand, DetailsResponseModel<LoginDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ICurrentUserService _currentUser;

    public RefreshTokenCommandHandler(
        IApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions,
        ICurrentUserService currentUser)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
        _currentUser = currentUser;
    }

    public async Task<DetailsResponseModel<LoginDto>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return InvalidToken("Refresh token is required.");

        var tokenHash = _jwtTokenService.HashRefreshToken(
            request.RefreshToken);

        // Read the token before taking the account lock used by rotation and deactivation.
        var storedToken = await _context.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
            return InvalidToken("Invalid or expired refresh token.");

        await using var transaction = await _context.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await _context.Users
            .FirstOrDefaultAsync(
                x => x.Id == storedToken.UserId &&
                     !x.IsDeleted && x.IsActive,
                cancellationToken);

        if (user is null)
            return InvalidToken("Invalid refresh token.");

        var now = DateTime.UtcNow;
        var updatedBy = _currentUser.UserId?.ToString();
        var rotated = await _context.RefreshTokens
            .Where(x => x.Id == storedToken.Id && !x.IsDeleted && x.RevokedAt == null && x.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.UpdatedAt, now)
                .SetProperty(x => x.UpdatedBy, updatedBy), cancellationToken);
        if (rotated == 0)
            return InvalidToken("Invalid or expired refresh token.");

        var newAccessToken = await _jwtTokenService.GenerateAccessTokenAsync(
            user, cancellationToken);

        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

        _context.RefreshTokens.Add(new Turabi_Ecommerce.Domain.Entities.RefreshToken
        {
            UserId = user.Id,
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