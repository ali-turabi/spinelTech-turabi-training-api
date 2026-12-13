using MediatR;
using Turabi_Ecommerce.Application.Features.Orders.GetStatuses.Dtos;

namespace Turabi_Ecommerce.Application.Features.Orders.GetStatuses.Queries;

public sealed record GetOrderStatusesQuery : IRequest<IReadOnlyList<OrderStatusDto>>;
