using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
namespace Turabi_Ecommerce.Application.Features.Account.Register.Commands;

public class RegisterCommand : IRequest<AbstractViewModel>
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
