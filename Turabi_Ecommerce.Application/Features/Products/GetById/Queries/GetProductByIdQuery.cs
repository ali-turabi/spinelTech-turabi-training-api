using MediatR;
using Turabi_Ecommerce.Application.Features.Products.Get.Queries;

namespace Turabi_Ecommerce.Application.Features.Products.GetById.Queries;

public class GetProductByIdQuery : IRequest<ProductDto?>
{
    public int Id { get; set; }
}