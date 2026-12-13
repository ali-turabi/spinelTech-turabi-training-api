using MediatR;

namespace Turabi_Ecommerce.Application.Features.Account.Sessions.Queries;

public sealed record GetSessionsQuery(int UserId, Guid CurrentId) : IRequest<IReadOnlyList<SessionDto>>;
