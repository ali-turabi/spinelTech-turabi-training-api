using MediatR;
using System.ComponentModel.DataAnnotations;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Common.Pagination;
using Turabi_Ecommerce.Application.Features.Products.Dtos;

namespace Turabi_Ecommerce.Application.Features.Products.Get.Queries;

public class GetProductsQuery
    : PaginationRequest, IRequest<ListResponseModel<ProductDto>>
{
    public bool StorefrontOnly { get; private set; }

    public void LimitToStorefront() => StorefrontOnly = true;

    public int? CategoryId { get; set; }

    public string? SearchTerm { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? MinPrice { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal? MaxPrice { get; set; }

    public bool? InStockOnly { get; set; }

    [RegularExpression("^(InStock|LowStock|OutOfStock)$")]
    public string? StockStatus { get; set; }

    public string SortBy { get; set; } = "Id";

    public bool SortDescending { get; set; } = false;
}
