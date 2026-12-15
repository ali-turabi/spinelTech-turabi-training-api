
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Services;
using Turabi_Ecommerce.Application.Features.Orders.Get.Queries;
using Turabi_Ecommerce.Application.Features.Orders.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.Get.Handlers;

public class GetOrdersQueryHandler
    : IRequestHandler<GetOrdersQuery, ListResponseModel<OrderDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;

    public GetOrdersQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ISystemLookupService systemLookupService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _systemLookupService = systemLookupService;
    }

    public async Task<ListResponseModel<OrderDto>> Handle(
        GetOrdersQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "User is not authenticated.");
        }

        int userId = _currentUserService.UserId.Value;

        var query = _context.Orders
            .AsNoTracking()
            .Where(o => !o.IsDeleted && o.UserId == userId);

        if (request.OrderId is int orderId)
            query = query.Where(o => o.Id == orderId);
        if (request.Status is int status)
            query = query.Where(o => o.Status == status);

        int totalCount = await query.CountAsync(cancellationToken);

        var orders = await query
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(o => new
            {
                o.Id,
                o.OrderDate,
                o.TotalAmount,
                o.Status
            })
            .ToListAsync(cancellationToken);

        var statusNames = await _systemLookupService
            .GetRequiredOrderStatusNamesAsync(
                orders.Select(o => o.Status), cancellationToken);

        var items = orders.Select(o => new OrderDto
        {
            Id = o.Id,
            OrderDate = o.OrderDate,
            TotalAmount = o.TotalAmount,
            Status = statusNames[o.Status]
        }).ToList();

        return new ListResponseModel<OrderDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}
