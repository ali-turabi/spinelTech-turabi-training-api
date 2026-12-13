using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class UserSession : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int UserId { get; set; }

    public DateTime? LastActivityAt { get; set; }

    public string? UserAgent { get; set; }

    public DateTime? RevokedAt { get; set; }

    public User User { get; set; } = null!;

    public ICollection<RefreshToken> RefreshTokens { get; set; }
        = new List<RefreshToken>();

    public bool IsActive => !RevokedAt.HasValue && !IsDeleted;
}
