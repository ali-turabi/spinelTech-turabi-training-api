
namespace Turabi_Ecommerce.Application.Common.Models;

public class DetailsResponseModel<T>
{
    public T? Data { get; set; }

    public bool Success { get; set; }

    public string? Message { get; set; }

    public List<string> Errors { get; set; } = new();
}
