using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;

namespace Turabi_Ecommerce.Application.Features.Categories.GetAll.Queries;

public class GetCategoriesQuery
    : PaginationRequest, IRequest<ListResponseModel<CategoryDto>>
{
    public string? Search { get; set; }
}
