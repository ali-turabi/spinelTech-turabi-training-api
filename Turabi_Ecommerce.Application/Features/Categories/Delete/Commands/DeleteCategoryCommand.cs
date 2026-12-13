
using MediatR;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Categories.Delete.Commands;

public class DeleteCategoryCommand : IRequest<AbstractViewModel>
{
    public int Id { get; set; }
}
