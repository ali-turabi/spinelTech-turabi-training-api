using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Account.Search.Dtos;

namespace Turabi_Ecommerce.Application.Features.Account.Search.Queries;

public sealed record SearchAccountsQuery(string? SearchTerm, int PageNumber, int PageSize, bool? IsActive)
    : IRequest<ListResponseModel<AccountSearchItem>>;
