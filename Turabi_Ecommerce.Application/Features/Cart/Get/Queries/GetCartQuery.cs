using MediatR;
using Turabi_Ecommerce.Application.Features.Cart.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.Cart.Get.Queries;

public class GetCartQuery : IRequest<CartDto>
{
}