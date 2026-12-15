
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Products.Get.Queries;
using Turabi_Ecommerce.Application.Features.Products.Dtos;

namespace Turabi_Ecommerce.Application.Features.Products.Get.Handlers;

public class GetProductsQueryHandler
    : IRequestHandler<GetProductsQuery, ListResponseModel<ProductDto>>
{
    private readonly IApplicationDbContext _context;

    public GetProductsQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ListResponseModel<ProductDto>> Handle(
        GetProductsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.Products
            .AsNoTracking()
            .Where(p => !p.IsDeleted);

        if (request.StorefrontOnly)
            query = query.Where(p => !p.Category.IsDeleted);

        // Filter by Category
        if (request.CategoryId.HasValue)
        {
            query = query.Where(
                p => p.CategoryId == request.CategoryId.Value);
        }

        // Search by Name or Description
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim();

            query = query.Where(p =>
                p.Name.Contains(search) ||
                (p.Description != null &&
                 p.Description.Contains(search)));
        }

        // Filter by Selling Price
        if (request.MinPrice.HasValue)
        {
            query = query.Where(
                p => p.SellingPrice >= request.MinPrice.Value);
        }

        if (request.MaxPrice.HasValue)
        {
            query = query.Where(
                p => p.SellingPrice <= request.MaxPrice.Value);
        }

        // Stock filter
        if (request.InStockOnly == true)
        {
            query = query.Where(
                p => p.StockQuantity > 0);
        }

        query = request.StockStatus switch
        {
            "InStock" => query.Where(p => p.StockQuantity > p.LowStockThreshold),
            "LowStock" => query.Where(p => p.StockQuantity > 0 && p.StockQuantity <= p.LowStockThreshold),
            "OutOfStock" => query.Where(p => p.StockQuantity == 0),
            _ => query
        };

        // Count after filtering
        var totalCount = await query.CountAsync(
            cancellationToken);

        // Sorting
        query = (request.SortBy ?? "Id")
            .Trim()
            .ToLowerInvariant() switch
        {
            "name" => request.SortDescending
                ? query.OrderByDescending(p => p.Name)
                    .ThenBy(p => p.Id)
                : query.OrderBy(p => p.Name)
                    .ThenBy(p => p.Id),

            "sellingprice" or "price" => request.SortDescending
                ? query.OrderByDescending(p => p.SellingPrice)
                    .ThenBy(p => p.Id)
                : query.OrderBy(p => p.SellingPrice)
                    .ThenBy(p => p.Id),



            "createdat" => request.SortDescending
                ? query.OrderByDescending(p => p.CreatedAt)
                    .ThenBy(p => p.Id)
                : query.OrderBy(p => p.CreatedAt)
                    .ThenBy(p => p.Id),

            _ => request.SortDescending
                ? query.OrderByDescending(p => p.Id)
                : query.OrderBy(p => p.Id)
        };

        // Pagination
        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);

        var products = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                PrimaryImagePath = p.Images.Where(i => !i.IsDeleted && i.IsPrimary).Select(i => i.ImagePath).FirstOrDefault(),
                Description = p.Description,
                SellingPrice = p.SellingPrice,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                PurchasePrice = p.PurchasePrice,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name
            })
            .ToListAsync(cancellationToken);

        return new ListResponseModel<ProductDto>
        {
            Items = products,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }
}
