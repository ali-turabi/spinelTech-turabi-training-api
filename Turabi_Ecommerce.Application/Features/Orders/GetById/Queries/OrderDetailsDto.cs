namespace Turabi_Ecommerce.Application.Features.Orders.GetById.Queries;

public class OrderDetailsDto
{
    public int Id { get; set; }

    public DateTime OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public int StatusId { get; set; }

    public string Status { get; set; } = string.Empty;

    public List<OrderItemDto> Items { get; set; } = new();
}