using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MediatR;
using Turabi_Ecommerce.Application.Common.Models;
namespace Turabi_Ecommerce.Application.Features.SystemLookups.Add.Commands;

public class AddSystemLookupCommand : IRequest<AbstractViewModel>
{
    [JsonIgnore] public int Id { get; set; }
    [Required, MaxLength(50)] public string Type { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Code { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;
    public int? NumericValue { get; set; }
    [MaxLength(300)] public string? Subject { get; set; }
    public string? Body { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
