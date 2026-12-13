namespace Turabi_Ecommerce.Application.Features.Orders.Notifications.Dtos;

public class OrderNotificationDto
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public DateTime OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public bool IsRead { get; set; }

    public int StatusId { get; set; }

    public string Status { get; set; } = string.Empty;

    public List<OrderNotificationItemDto> Items { get; set; } = new();
}
