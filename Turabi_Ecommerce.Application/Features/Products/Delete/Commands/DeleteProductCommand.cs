using MediatR;
using System.Text.Json.Serialization;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Products.Delete.Commands;

public class DeleteProductCommand : IRequest<AbstractViewModel>
{
    [JsonIgnore]
    public int Id { get; set; }
}