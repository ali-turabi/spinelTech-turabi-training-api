
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Services;
using Turabi_Ecommerce.Application.Features.Orders.GetById.Queries;
using Turabi_Ecommerce.Application.Features.Orders.GetById.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.GetById.Handlers;

public class GetOrderByIdQueryHandler
    : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto?>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ISystemLookupService _systemLookupService;

    public GetOrderByIdQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        ISystemLookupService systemLookupService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _systemLookupService = systemLookupService;
    }

    public async Task<OrderDetailsDto?> Handle(
        GetOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "User is not authenticated.");
        }

        int userId = _currentUserService.UserId.Value;

        if (request.Id <= 0)
            return null;

        var order = await _context.Orders
            .AsNoTracking()
            .Where(o =>
                o.Id == request.Id &&
                (request.IncludeOtherCustomers || o.UserId == userId) &&
                !o.IsDeleted)
            .Select(o => new
            {
                o.Id,
                o.OrderDate,
                o.TotalAmount,
                o.Status,
                Items = o.OrderItems
                    .Where(i => !i.IsDeleted)
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto
                    {
                        ProductId = i.ProductId,
                        ProductName = i.Product.Name,
                        ProductImagePath = i.Product.Images.Where(image => !image.IsDeleted && image.IsPrimary).Select(image => image.ImagePath).FirstOrDefault(),
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        TotalPrice = i.Quantity * i.UnitPrice
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (order is null)
            return null;

        var statusNames = await _systemLookupService
            .GetRequiredOrderStatusNamesAsync(
                new[] { order.Status }, cancellationToken);

        return new OrderDetailsDto
        {
            Id = order.Id,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            StatusId = order.Status,
            Status = statusNames[order.Status],
            Items = order.Items
        };
    }
}
