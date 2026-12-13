using MediatR;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Account.Search.Queries;

public sealed record AccountSearchItem(int Id, string FullName, string Email, string Role, int OrderCount, int DeliveredCount, decimal DeliveredTotal, bool IsActive);
