using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Products.Add.Commands;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Products.Add.Handlers;

public class AddProductCommandHandler
    : IRequestHandler<AddProductCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;

    public AddProductCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AbstractViewModel> Handle(
        AddProductCommand request,
        CancellationToken cancellationToken)
    {
        if (!request.PurchasePrice.HasValue ||
            !request.SellingPrice.HasValue ||
            request.PurchasePrice.Value < 0 ||
            request.SellingPrice.Value <= 0 ||
            request.StockQuantity < 0 || request.LowStockThreshold < 0 ||
            request.CategoryId <= 0)
        {
            return new AbstractViewModel
            {
                Success = false,
                Message = "Invalid product data."
            };
        }

        var categoryExists = await _context.Categories
            .AnyAsync(
                x => x.Id == request.CategoryId && !x.IsDeleted,
                cancellationToken);

        if (!categoryExists)
        {
            return new AbstractViewModel
            {
                Success = false,
                Message = "Category not found."
            };
        }

        bool isCreate = request.Id == 0;

        Product product;

        if (isCreate)
        {
            product = new Product
            {
                Name = request.Name,
                Description = request.Description,
                PurchasePrice = request.PurchasePrice.Value,
                SellingPrice = request.SellingPrice.Value,
                StockQuantity = request.StockQuantity,
                LowStockThreshold = request.LowStockThreshold ?? 10,
                CategoryId = request.CategoryId
            };

            _context.Products.Add(product);
        }
        else
        {
            var existingProduct = await _context.Products
                .FirstOrDefaultAsync(
                    x => x.Id == request.Id && !x.IsDeleted,
                    cancellationToken);

            if (existingProduct == null)
            {
                return new AbstractViewModel
                {
                    Success = false,
                    Message = "Product not found."
                };
            }

            product = existingProduct;

            product.Name = request.Name;
            product.Description = request.Description;
            product.PurchasePrice = request.PurchasePrice.Value;
            product.SellingPrice = request.SellingPrice.Value;
            product.StockQuantity = request.StockQuantity;
            product.LowStockThreshold = request.LowStockThreshold ?? product.LowStockThreshold;
            product.CategoryId = request.CategoryId;
            product.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new AbstractViewModel
        {
            EntityId = product.Id,
            Success = true,
            Message = isCreate
                ? "Product created successfully."
                : "Product updated successfully."
        };
    }
}