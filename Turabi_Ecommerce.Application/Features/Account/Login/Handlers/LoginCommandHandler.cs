using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Settings;
using Turabi_Ecommerce.Application.Features.Account.Login.Commands;
using Turabi_Ecommerce.Domain.Entities;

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
                Message = "Email and password are required."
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
                Message = "Invalid email or password."
            };
        }

        if (!user.IsActive)
            return new() { Success = false, Message = "Your account is inactive. Contact an administrator to reactivate it." };

        // 1. Create a new session for this login
        var session = new UserSession
        {
            UserAgent = request.UserAgent is { Length: > 512 } agent ? agent[..512] : request.UserAgent,
            Id = Guid.NewGuid(),
            UserId = user.Id
        };

        _context.UserSessions.Add(session);

        // 2. Generate access token using the session ID
        var accessToken = await _jwtTokenService.GenerateAccessTokenAsync(
            user, session.Id, cancellationToken);

        // 3. Generate refresh token
        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        // 4. Store refresh token linked to the session
        _context.RefreshTokens.Add(new Turabi_Ecommerce.Domain.Entities.RefreshToken
        {
            UserId = user.Id,
            SessionId = session.Id,
            TokenHash = _jwtTokenService.HashRefreshToken(
                refreshToken),
            CreatedBy = user.Id.ToString(),
            ExpiresAt = DateTime.UtcNow.AddDays(
                _jwtSettings.RefreshTokenDays)
        });

        // 5. Save session and refresh token together
        await _context.SaveChangesAsync(cancellationToken);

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
