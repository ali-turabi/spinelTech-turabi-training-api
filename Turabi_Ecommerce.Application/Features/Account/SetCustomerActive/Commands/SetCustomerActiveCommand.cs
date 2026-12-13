using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MediatR;

namespace Turabi_Ecommerce.Application.Features.Account.SetCustomerActive.Commands;

public sealed record SetCustomerActiveCommand(
    [Range(1, int.MaxValue)] int CustomerId,
    [property: JsonRequired] bool IsActive
) : IRequest<bool>;
