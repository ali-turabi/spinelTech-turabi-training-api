using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Login.Commands;

namespace Turabi_Ecommerce.Application.Features.Account.RefreshToken.Commands;

public class RefreshTokenCommand : IRequest<DetailsResponseModel<LoginDto>>
{
    public string RefreshToken { get; set; } = string.Empty;
}