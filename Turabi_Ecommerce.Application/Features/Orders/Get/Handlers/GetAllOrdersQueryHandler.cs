using Turabi_Ecommerce.Application.Common.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Services;
using Turabi_Ecommerce.Application.Features.Orders.Get.Queries;
using Turabi_Ecommerce.Application.Features.Orders.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.Get.Handlers;

public class GetAllOrdersQueryHandler
    : IRequestHandler<GetAllOrdersQuery, AdminOrderPage>
{
    private readonly IApplicationDbContext _context;
    private readonly ISystemLookupService _systemLookupService;

    public GetAllOrdersQueryHandler(
        IApplicationDbContext context,
        ISystemLookupService systemLookupService)
    {
        _context = context;
        _systemLookupService = systemLookupService;
    }

    public async Task<AdminOrderPage> Handle(
        GetAllOrdersQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.Orders
            .AsNoTracking()
            .Where(o => !o.IsDeleted);

        decimal? deliveredOrderTotal = null;
        if (request.CustomerId is int customerId)
        {
            query = query.Where(o => o.UserId == customerId);
            var delivered = await _systemLookupService.GetRequiredOrderStatusNumericValueAsync(
                SystemLookupKeys.Delivered, cancellationToken);
            deliveredOrderTotal = await query.Where(o => o.Status == delivered)
                .SumAsync(o => o.TotalAmount, cancellationToken);
        }

        if (request.OrderId is int orderId)
            query = query.Where(o => o.Id == orderId);

        // Filter by status
        if (request.Status.HasValue)
        {
            var status = await _systemLookupService
                .FindActiveOrderStatusByNumericValueAsync(
                    request.Status.Value, cancellationToken);

            if (status is null)
            {
                return new AdminOrderPage
                {
                    TotalCount = 0,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize
                };
            }

            query = query.Where(o => o.Status == request.Status.Value);
        }

        // Total count before pagination
        var totalCount = await query.CountAsync(cancellationToken);

        // Pagination
        var orders = await query
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(o => new
            {
                o.Id,
                o.UserId,
                CustomerName = o.User.FullName,
                o.OrderDate,
                o.TotalAmount,
                o.IsRead,
                o.Status
            })
            .ToListAsync(cancellationToken);

        var statusNames = await _systemLookupService
            .GetRequiredOrderStatusNamesAsync(
                orders.Select(o => o.Status), cancellationToken);

        // Manual mapping
        var items = orders.Select(o => new AdminOrderDto
        {
            Id = o.Id,
            UserId = o.UserId,
            CustomerName = o.CustomerName,
            OrderDate = o.OrderDate,
            TotalAmount = o.TotalAmount,
            IsRead = o.IsRead,
            Status = statusNames[o.Status]
        }).ToList();

        return new AdminOrderPage
        {
            Items = items,
            DeliveredOrderTotal = deliveredOrderTotal,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}
