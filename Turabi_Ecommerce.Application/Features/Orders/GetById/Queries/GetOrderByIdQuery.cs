using MediatR;
using Turabi_Ecommerce.Application.Features.Orders.GetById.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.GetById.Queries;

public class GetOrderByIdQuery : IRequest<OrderDetailsDto?>
{
    public int Id { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IncludeOtherCustomers { get; init; }
}