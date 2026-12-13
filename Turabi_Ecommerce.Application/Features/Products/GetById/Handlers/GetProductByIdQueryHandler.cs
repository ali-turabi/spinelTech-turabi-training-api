using Turabi_Ecommerce.Application.Features.Images.Dtos;

using MediatR;
using Turabi_Ecommerce.Application.Features.Images;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Products.Get.Queries;
using Turabi_Ecommerce.Application.Features.Products.GetById.Queries;

namespace Turabi_Ecommerce.Application.Features.Products.GetById.Handlers;

public class GetProductByIdQueryHandler
    : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    private readonly IApplicationDbContext _context;

    public GetProductByIdQueryHandler(
        IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ProductDto?> Handle(
        GetProductByIdQuery request,
        CancellationToken cancellationToken)
    {
        return await _context.Products
            .AsNoTracking()
            .Where(p =>
                p.Id == request.Id &&
                !p.IsDeleted)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                PrimaryImagePath = p.Images.Where(i => !i.IsDeleted && i.IsPrimary).Select(i => i.ImagePath).FirstOrDefault(),
                Images = p.Images.Where(i => !i.IsDeleted).OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id)
                    .Select(i => new ProductImageDto(i.Id, i.ImagePath, i.IsPrimary, i.DisplayOrder)).ToList(),
                Description = p.Description,
                SellingPrice = p.SellingPrice,
                PurchasePrice = p.PurchasePrice,
                StockQuantity = p.StockQuantity,
                LowStockThreshold = p.LowStockThreshold,
                CategoryId = p.CategoryId,
                CategoryName = p.Category.Name
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
