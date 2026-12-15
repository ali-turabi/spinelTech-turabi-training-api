using Turabi_Ecommerce.Application.Common.Constants;
using Turabi_Ecommerce.Application.Common.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Search.Queries;
using Turabi_Ecommerce.Application.Features.Account.Search.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.Search.Handlers;

public sealed class SearchAccountsQueryHandler(IApplicationDbContext context, ISystemLookupService lookups)
    : IRequestHandler<SearchAccountsQuery, ListResponseModel<AccountSearchItem>>
{
    public async Task<ListResponseModel<AccountSearchItem>> Handle(
        SearchAccountsQuery request, CancellationToken cancellationToken)
    {
        var users = context.Users.AsNoTracking().Where(user => !user.IsDeleted && user.Role == "CUSTOMER");
        if (request.IsActive is bool active) users = users.Where(user => user.IsActive == active);
        var term = request.SearchTerm?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var accountId = int.TryParse(term, out var id) ? id : 0;
            var normalizedTerm = term.ToUpperInvariant();
            users = users.Where(user => user.Id == accountId ||
                user.FullName.ToUpper().Contains(normalizedTerm) || user.Email.ToUpper().Contains(normalizedTerm));
        }

        var count = await users.CountAsync(cancellationToken);
        var delivered = await lookups.GetRequiredOrderStatusNumericValueAsync(
            SystemLookupKeys.Delivered, cancellationToken);
        var orders = context.Orders.Where(order => !order.IsDeleted);
        var items = await users.OrderBy(user => user.FullName).ThenBy(user => user.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(user => new AccountSearchItem(
                user.Id, user.FullName, user.Email, user.Role,
                orders.Count(order => order.UserId == user.Id),
                orders.Count(order => order.UserId == user.Id && order.Status == delivered),
                orders.Where(order => order.UserId == user.Id && order.Status == delivered)
                    .Sum(order => (decimal?)order.TotalAmount) ?? 0, user.IsActive))
            .ToListAsync(cancellationToken);

        return new ListResponseModel<AccountSearchItem>
        {
            Items = items,
            TotalCount = count,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}
