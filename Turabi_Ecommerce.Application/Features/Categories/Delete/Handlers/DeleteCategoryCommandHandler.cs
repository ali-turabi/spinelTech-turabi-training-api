
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Categories.Delete.Commands;

namespace Turabi_Ecommerce.Application.Features.Categories.Delete.Handlers;

public class DeleteCategoryCommandHandler
    : IRequestHandler<DeleteCategoryCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;

    public DeleteCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AbstractViewModel> Handle(
        DeleteCategoryCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Id <= 0)
        {
            return new AbstractViewModel
            {
                Success = false,
                Message = "Invalid category ID."
            };
        }

        var category = await _context.Categories
            .FirstOrDefaultAsync(
                x => x.Id == request.Id && !x.IsDeleted,
                cancellationToken);

        if (category == null)
        {
            return new AbstractViewModel
            {
                Success = false,
                Message = "Category not found."
            };
        }

        category.IsDeleted = true;

        await _context.SaveChangesAsync(cancellationToken);

        return new AbstractViewModel
        {
            Success = true,
            Message = "Category deleted successfully.",
            EntityId = category.Id
        };
    }
}
