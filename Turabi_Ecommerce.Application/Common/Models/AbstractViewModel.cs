
namespace Turabi_Ecommerce.Application.Common.Models;

public class AbstractViewModel
{
    public int? EntityId { get; set; }

    public bool Success { get; set; }

    public string? Message { get; set; }

    public List<string> Errors { get; set; } = new();
}

