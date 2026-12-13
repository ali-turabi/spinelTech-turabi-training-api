using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class User : BaseEntity
{
    public int Id { get; set; }

    public bool IsActive { get; set; } = true;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? ProfileImagePath { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = "CUSTOMER";

    public ICollection<UserSession> Sessions { get; set; }
        = new List<UserSession>();
}