using MediatR;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Orders.GetStatuses.Dtos;
using Turabi_Ecommerce.Application.Features.Orders.GetStatuses.Queries;

namespace Turabi_Ecommerce.Application.Features.Orders.GetStatuses.Handlers;

public sealed class GetOrderStatusesQueryHandler(ISystemLookupService lookups)
    : IRequestHandler<GetOrderStatusesQuery, IReadOnlyList<OrderStatusDto>>
{
    public async Task<IReadOnlyList<OrderStatusDto>> Handle(GetOrderStatusesQuery request, CancellationToken cancellationToken)
    {
        var names = await lookups.GetRequiredOrderStatusNamesAsync(Enumerable.Range(0, 5), cancellationToken);
        return names.OrderBy(status => status.Key)
            .Select(status => new OrderStatusDto(status.Key, status.Value))
            .ToArray();
    }
}
