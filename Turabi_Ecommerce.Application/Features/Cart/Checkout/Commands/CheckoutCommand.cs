using MediatR;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Cart.Checkout.Commands;

public class CheckoutCommand : IRequest<AbstractViewModel>
{
}