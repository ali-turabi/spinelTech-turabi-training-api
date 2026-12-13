using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class RefreshToken : BaseEntity
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public Guid SessionId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public User User { get; set; } = null!;

    public UserSession Session { get; set; } = null!;

    public bool IsExpired =>
        DateTime.UtcNow >= ExpiresAt;

    public bool IsRevoked =>
        RevokedAt.HasValue;

    public bool IsActive =>
        !IsExpired && !IsRevoked && !IsDeleted;
}