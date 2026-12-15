using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.Login.Commands;

public class LoginCommand : IRequest<DetailsResponseModel<LoginDto>>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

