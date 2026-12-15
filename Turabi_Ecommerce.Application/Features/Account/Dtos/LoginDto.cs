namespace Turabi_Ecommerce.Application.Features.Account.Dtos;

public class LoginDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}
