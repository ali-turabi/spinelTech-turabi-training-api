using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Categories.Add.Commands;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Categories.Add.Handlers;

public class AddCategoryCommandHandler
    : IRequestHandler<AddCategoryCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;

    public AddCategoryCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AbstractViewModel> Handle(
        AddCategoryCommand request,
        CancellationToken cancellationToken)
    {
        Category category;

        bool isCreate = request.Id == 0;

        if (isCreate)
        {
            // CREATE CATEGORY
            category = new Category
            {
                Name = request.Name,
                Description = request.Description
            };

            _context.Categories.Add(category);
        }
        else
        {
            // UPDATE CATEGORY
            var existingCategory = await _context.Categories
                .FirstOrDefaultAsync(
                    x => x.Id == request.Id && !x.IsDeleted,
                    cancellationToken);

            if (existingCategory == null)
            {
                return new AbstractViewModel
                {
                    EntityId = request.Id,
                    Success = false,
                    Message = "Category not found",
                    Errors = new List<string>
                    {
                        "The specified category does not exist."
                    }
                };
            }

            category = existingCategory;
            category.Name = request.Name;
            category.Description = request.Description;
        }

        // SAVE CREATE OR UPDATE
        await _context.SaveChangesAsync(cancellationToken);

        return new AbstractViewModel
        {
            EntityId = category.Id,
            Success = true,
            Message = isCreate
                ? "Category created successfully"
                : "Category updated successfully"
        };
    }
}
