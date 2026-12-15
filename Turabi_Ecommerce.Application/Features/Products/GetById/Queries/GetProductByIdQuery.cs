using MediatR;
using Turabi_Ecommerce.Application.Features.Products.Dtos;

namespace Turabi_Ecommerce.Application.Features.Products.GetById.Queries;

public class GetProductByIdQuery : IRequest<ProductDto?>
{
    public int Id { get; set; }
}