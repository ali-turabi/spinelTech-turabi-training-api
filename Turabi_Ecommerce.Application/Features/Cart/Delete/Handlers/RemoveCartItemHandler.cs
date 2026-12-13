using Turabi_Ecommerce.Application.Features.Cart.Delete.Commands;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;

namespace Turabi_Ecommerce.Application.Features.Cart.Delete.Handlers;

public sealed class RemoveCartItemHandler(IApplicationDbContext db, ICurrentUserService user)
    : IRequestHandler<RemoveCartItem, AbstractViewModel>
{
    public async Task<AbstractViewModel> Handle(RemoveCartItem request, CancellationToken ct)
    {
        var item = await db.CartItems.SingleOrDefaultAsync(i => i.Id == request.Id &&
            !i.IsDeleted && !i.Cart.IsDeleted && i.Cart.UserId == user.UserId, ct);
        if (item is null) return new() { Success = false, Message = "Cart item not found." };
        item.IsDeleted = true;
        await db.SaveChangesAsync(ct);
        return new() { Success = true, Message = "Item removed from your cart." };
    }
}
