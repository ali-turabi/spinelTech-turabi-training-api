using Turabi_Ecommerce.Application.Features.Notifications.GetUnreadCount.Queries;
using System.Data;
using System.Linq.Expressions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

using Turabi_Ecommerce.Application.Features.Notifications.Services;

namespace Turabi_Ecommerce.Application.Features.Notifications.GetUnreadCount.Handlers;

public sealed class GetUnreadNotificationsHandler(IApplicationDbContext db, ICurrentUserService current)
    : IRequestHandler<GetUnreadNotifications, DetailsResponseModel<int>>
{
    private readonly NotificationQueries queries = new(db, current);

    public async Task<DetailsResponseModel<int>> Handle(GetUnreadNotifications request, CancellationToken ct)
        => new() { Success = true, Data = await queries.Unread(queries.AdministratorId).CountAsync(ct) };
}
