using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Application.Features.Orders.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.Get.Queries;

public class GetOrdersQuery
    : PaginationRequest, IRequest<ListResponseModel<OrderDto>>
{
    public int? OrderId { get; set; }
    public int? Status { get; set; }
}