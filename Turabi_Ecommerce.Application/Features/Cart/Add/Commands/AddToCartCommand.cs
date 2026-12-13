
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Cart.Add.Commands;

public class AddToCartCommand : IRequest<AbstractViewModel>
{
    [JsonIgnore]
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
