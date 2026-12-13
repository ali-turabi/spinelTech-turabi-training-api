
namespace Turabi_Ecommerce.Application.Common.Models;

public class ListResponseModel<T>
{
    public List<T> Items { get; set; } = new();

    public int TotalCount { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalPages =>
        PageNumber == -1
            ? (TotalCount > 0 ? 1 : 0)
            : PageSize > 0
                ? (int)Math.Ceiling((double)TotalCount / PageSize)
                : 0;

    public bool HasPreviousPage =>
        PageNumber != -1 && PageNumber > 1;

    public bool HasNextPage =>
        PageNumber != -1 && PageNumber < TotalPages;
}
