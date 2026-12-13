using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Products.Add.Commands;

public class AddProductCommand : IRequest<AbstractViewModel>
{
    [JsonIgnore]
    public int Id { get; set; }

    [Required(ErrorMessage = "Product name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Purchase price is required.")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? PurchasePrice { get; set; }

    [Required(ErrorMessage = "Selling price is required.")]
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    public decimal? SellingPrice { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Range(0, int.MaxValue)]
    public int? LowStockThreshold { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}