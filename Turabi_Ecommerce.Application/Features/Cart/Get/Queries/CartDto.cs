namespace Turabi_Ecommerce.Application.Features.Cart.Get.Queries;

public class CartDto
{
    public int CartId { get; set; }
    public List<CartItemDto> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
}