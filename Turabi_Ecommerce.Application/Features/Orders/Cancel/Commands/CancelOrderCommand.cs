using MediatR;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Orders.Cancel.Commands;

public class CancelOrderCommand : IRequest<AbstractViewModel>
{
    public int Id { get; set; }
}