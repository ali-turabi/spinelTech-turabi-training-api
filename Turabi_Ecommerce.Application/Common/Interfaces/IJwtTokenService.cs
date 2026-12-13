
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface IJwtTokenService
{
    Task<string> GenerateAccessTokenAsync(
        User user,
        Guid sessionId,
        CancellationToken cancellationToken = default);

    string GenerateRefreshToken();

    string HashRefreshToken(string refreshToken);
}
