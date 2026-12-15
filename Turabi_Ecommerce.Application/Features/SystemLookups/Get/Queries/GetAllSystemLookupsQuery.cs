using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Application.Features.SystemLookups.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.SystemLookups.Get.Queries;

public class GetAllSystemLookupsQuery : PaginationRequest, IRequest<ListResponseModel<SystemLookupDto>>
{
    public string? Type { get; set; }
    public bool MatchPartialType { get; set; }
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
}
