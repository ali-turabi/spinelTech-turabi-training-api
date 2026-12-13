using Turabi_Ecommerce.Application.Features.Images.Dtos;
using Turabi_Ecommerce.Application.Features.Images;

namespace Turabi_Ecommerce.Application.Features.Products.Get.Queries;

public class ProductDto
{
    public string? PrimaryImagePath { get; set; }
    public IReadOnlyList<ProductImageDto>? Images { get; set; }

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal SellingPrice { get; set; }

    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; }
    public string StockStatus => StockQuantity == 0 ? "OutOfStock" : StockQuantity <= LowStockThreshold ? "LowStock" : "InStock";

    public int CategoryId { get; set; }

    public decimal? PurchasePrice { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}
