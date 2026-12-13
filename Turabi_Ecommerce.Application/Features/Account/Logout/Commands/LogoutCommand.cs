using MediatR;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Account.Logout.Commands;

public class LogoutCommand : IRequest<AbstractViewModel>
{
    public string RefreshToken { get; set; } = string.Empty;
}