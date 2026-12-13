using MediatR;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Account.Search.Queries;

public sealed record SearchAccountsQuery(string? SearchTerm, int PageNumber, int PageSize, bool? IsActive)
    : IRequest<ListResponseModel<AccountSearchItem>>;
