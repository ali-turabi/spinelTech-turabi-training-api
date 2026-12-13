using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;

namespace Turabi_Ecommerce.Application.Features.Orders.Get.Queries;

public class GetAllOrdersQuery
    : PaginationRequest, IRequest<AdminOrderPage>
{
    public int? CustomerId { get; set; }
    public int? OrderId { get; set; }
    public int? Status { get; set; }
}
