
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Categories.GetAll.Queries;
using Turabi_Ecommerce.Application.Features.Categories.GetAll.Dtos;

namespace Turabi_Ecommerce.Application.Features.Categories.GetAll.Handlers;

public class GetCategoriesQueryHandler
    : IRequestHandler<GetCategoriesQuery, ListResponseModel<CategoryDto>>
{
    private readonly IApplicationDbContext _context;

    public GetCategoriesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ListResponseModel<CategoryDto>> Handle(
        GetCategoriesQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.Categories
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(x => x.Name.Contains(search) ||
                (x.Description != null && x.Description.Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var lastPage = Math.Max(1, (int)Math.Ceiling((double)totalCount / request.PageSize));
        var pageNumber = request.PageNumber == -1 ? -1 : Math.Min(request.PageNumber, lastPage);

        List<CategoryDto> items;

        if (request.PageNumber == -1)
        {
            // Return all categories
            items = await query
                .OrderBy(x => x.Id)
                .Select(x => new CategoryDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    ImagePath = x.ImagePath,
                    Description = x.Description
                })
                .ToListAsync(cancellationToken);
        }
        else
        {
            // Return categories with pagination
            items = await query
                .OrderBy(x => x.Id)
                .Skip((pageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(x => new CategoryDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    ImagePath = x.ImagePath,
                    Description = x.Description
                })
                .ToListAsync(cancellationToken);
        }

        return new ListResponseModel<CategoryDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = request.PageSize
        };
    }
}
