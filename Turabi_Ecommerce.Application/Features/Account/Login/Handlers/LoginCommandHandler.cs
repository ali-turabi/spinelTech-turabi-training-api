using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Settings;
using Turabi_Ecommerce.Application.Features.Account.Login.Commands;
using Turabi_Ecommerce.Application.Features.Account.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.Login.Handlers;

public class LoginCommandHandler
    : IRequestHandler<LoginCommand, DetailsResponseModel<LoginDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;

    public LoginCommandHandler(
        IApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
    }

    public async Task<DetailsResponseModel<LoginDto>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return new()
            {
                Success = false,
                NotificationCode = "UI_LOGIN_REQUIRED", Message = "Email and password are required."
            };
        }

        var email = request.Email.Trim();

        var user = await _context.Users
            .FirstOrDefaultAsync(
                x => x.Email == email && !x.IsDeleted,
                cancellationToken);

        if (user is null ||
            !BCrypt.Net.BCrypt.Verify(
                request.Password, user.PasswordHash))
        {
            return new()
            {
                Success = false,
                NotificationCode = "UI_LOGIN_INVALID", Message = "Invalid email or password."
            };
        }

        if (!user.IsActive)
            return new() { Success = false, NotificationCode = "UI_ACCOUNT_INACTIVE", Message = "Your account is inactive. Contact an administrator to reactivate it." };

        await using var transaction = await _context.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var canSignIn = await _context.Users.AnyAsync(
            x => x.Id == user.Id && x.IsActive && !x.IsDeleted &&
                x.PasswordHash == user.PasswordHash && x.Role == user.Role,
            cancellationToken);
        if (!canSignIn)
            return new() { Success = false, NotificationCode = "UI_ACCOUNT_CHANGED", Message = "Account changed. Sign in again." };

        var accessToken = await _jwtTokenService.GenerateAccessTokenAsync(user, cancellationToken);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        _context.RefreshTokens.Add(new Turabi_Ecommerce.Domain.Entities.RefreshToken
        {
            UserId = user.Id,
            TokenHash = _jwtTokenService.HashRefreshToken(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenDays)
        });
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new()
        {
            Success = true,
            Message = "Login successful.",
            Data = new LoginDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken
            }
        };
    }
}
