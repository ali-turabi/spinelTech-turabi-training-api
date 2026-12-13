namespace Turabi_Ecommerce.Application.Features.Cart.Get.Queries;

public class CartItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? ProductImagePath { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}