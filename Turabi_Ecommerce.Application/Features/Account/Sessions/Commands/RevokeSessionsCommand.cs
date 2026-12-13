using MediatR;

namespace Turabi_Ecommerce.Application.Features.Account.Sessions.Commands;

public sealed record RevokeSessionsCommand(int UserId, Guid CurrentId, Guid? TargetId = null, bool KeepCurrent = false)
    : IRequest<IReadOnlyList<Guid>>;
