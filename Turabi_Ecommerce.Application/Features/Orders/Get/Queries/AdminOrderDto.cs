namespace Turabi_Ecommerce.Application.Features.Orders.Get.Queries;

public class AdminOrderDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? CustomerName { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public bool IsRead { get; set; }
    public string Status { get; set; } = string.Empty;
}