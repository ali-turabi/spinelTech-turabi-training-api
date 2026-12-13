using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
namespace Turabi_Ecommerce.Application.Features.Account.Login.Commands;

public class LoginCommand : IRequest<DetailsResponseModel<LoginDto>>
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string? UserAgent { get; set; }

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

