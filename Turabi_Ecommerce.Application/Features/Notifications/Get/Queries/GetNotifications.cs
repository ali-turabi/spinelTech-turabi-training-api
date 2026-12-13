using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Notifications.Get.Queries;

public sealed class GetNotifications : PaginationRequest, IRequest<ListResponseModel<NotificationDto>>
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string? Type { get; set; }
    public bool? IsResolved { get; set; }
    public bool? IsRead { get; set; }
    public bool OldestFirst { get; set; }
}
