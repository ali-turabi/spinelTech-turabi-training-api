
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Features.Cart.Get.Queries;
using Turabi_Ecommerce.Application.Features.Cart.Get.Dtos;

namespace Turabi_Ecommerce.Application.Features.Cart.Get.Handlers;

public class GetCartQueryHandler : IRequestHandler<GetCartQuery, CartDto>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public GetCartQueryHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<CartDto> Handle(
        GetCartQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "User is not authenticated.");
        }

        int userId = _currentUserService.UserId.Value;

        var cart = await _context.Carts
            .AsNoTracking()
            .Where(c => c.UserId == userId && !c.IsDeleted)
            .Select(c => new
            {
                c.Id,
                Items = c.CartItems
                    .Where(ci => !ci.IsDeleted)
                    .Select(ci => new
                    {
                        ci.Id,
                        ci.ProductId,
                        ProductName = ci.Product.Name,
                        ProductImagePath = ci.Product.Images.Where(i => !i.IsDeleted && i.IsPrimary).Select(i => i.ImagePath).FirstOrDefault(),
                        ci.Quantity,
                        UnitPrice = ci.Product.SellingPrice
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (cart == null)
            return new CartDto();

        var items = cart.Items.Select(ci => new CartItemDto
        {
            Id = ci.Id,
            ProductId = ci.ProductId,
            ProductName = ci.ProductName,
            ProductImagePath = ci.ProductImagePath,
            Quantity = ci.Quantity,
            UnitPrice = ci.UnitPrice,
            TotalPrice = ci.Quantity * ci.UnitPrice
        }).ToList();

        return new CartDto
        {
            CartId = cart.Id,
            Items = items,
            TotalAmount = items.Sum(i => i.TotalPrice)
        };
    }
}
