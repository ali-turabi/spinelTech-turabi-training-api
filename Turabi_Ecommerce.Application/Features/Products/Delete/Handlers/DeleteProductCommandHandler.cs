
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Products.Delete.Commands;

namespace Turabi_Ecommerce.Application.Features.Products.Delete.Handlers;

public class DeleteProductCommandHandler
    : IRequestHandler<DeleteProductCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;

    public DeleteProductCommandHandler(
        IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AbstractViewModel> Handle(
        DeleteProductCommand request,
        CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .FirstOrDefaultAsync(
                p => p.Id == request.Id && !p.IsDeleted,
                cancellationToken);

        if (product == null)
        {
            return new AbstractViewModel
            {
                Success = false,
                Message = "Product not found."
            };
        }

        // Soft Delete
        product.IsDeleted = true;
        product.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return new AbstractViewModel
        {
            EntityId = product.Id,
            Success = true,
            Message = "Product deleted successfully."
        };
    }
}
