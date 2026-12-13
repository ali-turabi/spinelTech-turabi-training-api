using Turabi_Ecommerce.Application.Features.Notifications.Dtos;
using Turabi_Ecommerce.Application.Features.Notifications.Get.Queries;
using System.Data;
using System.Linq.Expressions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

using Turabi_Ecommerce.Application.Features.Notifications.Services;

namespace Turabi_Ecommerce.Application.Features.Notifications.Get.Handlers;

public sealed class GetNotificationsHandler(IApplicationDbContext db, ICurrentUserService current)
    : IRequestHandler<GetNotifications, ListResponseModel<NotificationDto>>
{
    private readonly NotificationQueries queries = new(db, current);

    public async Task<ListResponseModel<NotificationDto>> Handle(GetNotifications request, CancellationToken ct)
    {
        var adminId = queries.AdministratorId;
        var query = queries.Accessible(adminId).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(n => n.Title.Contains(term) || n.Message.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(request.Category))
            query = query.Where(n => n.Category == request.Category);
        if (!string.IsNullOrWhiteSpace(request.Type))
            query = query.Where(n => n.NotificationType == request.Type);
        if (request.IsResolved is bool resolved)
            query = query.Where(n => n.IsResolved == resolved);
        if (request.IsRead is bool isRead)
            query = query.Where(n => n.Receipts.Any(r => r.AdministratorId == adminId) == isRead);

        var count = await query.CountAsync(ct);
        var page = Math.Clamp(request.PageNumber, 1, Math.Max(1, (int)Math.Ceiling((double)count / request.PageSize)));
        var sorted = request.OldestFirst
            ? query.OrderBy(n => n.CreatedAt).ThenBy(n => n.Id)
            : query.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id);
        return new()
        {
            Items = await sorted.Skip((page - 1) * request.PageSize).Take(request.PageSize)
                .Select(NotificationQueries.Project(adminId)).ToListAsync(ct),
            TotalCount = count,
            PageNumber = page,
            PageSize = request.PageSize
        };
    }
}

