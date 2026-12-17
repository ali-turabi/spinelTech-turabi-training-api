using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.SystemLookups.Get.Queries;
using Turabi_Ecommerce.Application.Features.SystemLookups.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.SystemLookups.Get.Handlers;

public class GetAllSystemLookupsQueryHandler : IRequestHandler<GetAllSystemLookupsQuery, ListResponseModel<SystemLookupDto>>
{
    private readonly IApplicationDbContext _context;
    public GetAllSystemLookupsQueryHandler(IApplicationDbContext context) => _context = context;
    public async Task<ListResponseModel<SystemLookupDto>> Handle(GetAllSystemLookupsQuery request, CancellationToken ct)
    {
        var query = _context.SystemLookups.AsNoTracking().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(request.Type))
        {
            string type = request.Type.Trim().ToUpperInvariant();
            query = type == "OTHER"
                ? query.Where(x => x.Type != "EMAIL_TEMPLATE" && x.Type != "NOTIFICATION_TEMPLATE")
                : request.MatchPartialType
                ? query.Where(x => x.Type.Contains(type))
                : query.Where(x => x.Type == type);
        }
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string search = request.Search.Trim();
            query = query.Where(x => x.Code.Contains(search) || x.Name.Contains(search));
        }
        if (request.IsActive.HasValue) query = query.Where(x => x.IsActive == request.IsActive.Value);
        int count = await query.CountAsync(ct);
        int page = Math.Max(1, request.PageNumber);
        var items = await query.OrderBy(x => x.Type).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Skip((page - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new SystemLookupDto
            {
                Id = x.Id,
                Type = x.Type,
                Code = x.Code,
                Name = x.Name,
                NumericValue = x.NumericValue,
                Subject = x.Subject,
                Body = x.Body,
                IsActive = x.IsActive,
                SortOrder = x.SortOrder
            }).ToListAsync(ct);
        return new() { Items = items, TotalCount = count, PageNumber = page, PageSize = request.PageSize };
    }
}
