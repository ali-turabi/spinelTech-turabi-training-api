using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;

namespace Turabi_Ecommerce.Application.Features.Orders.Get.Queries;

public sealed class AdminOrderPage : ListResponseModel<AdminOrderDto>
{
    public decimal? DeliveredOrderTotal { get; set; }
}
