using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class Product : BaseEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal? PurchasePrice { get; set; }

    public decimal SellingPrice { get; set; }

    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; } = 10;

    public int CategoryId { get; set; }

    public ICollection<ProductImage> Images { get; set; } = [];

    public Category Category { get; set; } = null!;
}