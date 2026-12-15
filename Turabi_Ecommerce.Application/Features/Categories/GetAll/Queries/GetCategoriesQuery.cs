using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Application.Features.Categories.GetAll.Dtos;

namespace Turabi_Ecommerce.Application.Features.Categories.GetAll.Queries;

public class GetCategoriesQuery
    : PaginationRequest, IRequest<ListResponseModel<CategoryDto>>
{
    public string? Search { get; set; }
}
