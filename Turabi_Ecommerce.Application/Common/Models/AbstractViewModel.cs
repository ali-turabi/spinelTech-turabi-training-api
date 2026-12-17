
namespace Turabi_Ecommerce.Application.Common.Models;

public class AbstractViewModel
{
    public int? EntityId { get; set; }

    public bool Success { get; set; }

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? NotificationCode { get; set; }

    public string? Message { get; set; }

    public List<string> Errors { get; set; } = new();
}

