using Turabi_Ecommerce.Application.Common.Services;
using MediatR;

namespace Turabi_Ecommerce.Application.Features.SystemLookups.Get.Queries;

public sealed record GetToastTemplates : IRequest<NotificationText[]>;

public sealed class GetToastTemplatesHandler(NotificationTemplates templates)
    : IRequestHandler<GetToastTemplates, NotificationText[]>
{
    public Task<NotificationText[]> Handle(GetToastTemplates request, CancellationToken ct)
        => templates.PublicAsync(ct);
}
