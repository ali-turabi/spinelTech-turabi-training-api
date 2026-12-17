using MediatR;
using Turabi_Ecommerce.Application.Common.Services;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Orders.UpdateStatus.Commands;

public class UpdateOrderStatusCommand : IRequest<UpdateOrderStatusResult>
{
    [JsonIgnore]
    public int Id { get; set; }

    [Required]
    public int? Status { get; set; }
}

public sealed class UpdateOrderStatusResult : AbstractViewModel
{
    public NotificationText? Toast { get; init; }
}
