namespace Turabi_Ecommerce.Application.Features.Account.Profile.Dtos;

public sealed class UserProfileDto
{
    public int Id { get; set; }
    public bool HasProfileImage { get; set; }
    public string? ProfileImagePath { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
