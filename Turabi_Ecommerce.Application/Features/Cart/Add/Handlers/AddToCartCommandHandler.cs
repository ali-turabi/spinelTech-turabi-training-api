
using System.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Application.Features.Cart.Add.Commands;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Features.Cart.Add.Handlers;

public class AddToCartCommandHandler
    : IRequestHandler<AddToCartCommand, AbstractViewModel>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public AddToCartCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<AbstractViewModel> Handle(
        AddToCartCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsAuthenticated ||
            !_currentUserService.UserId.HasValue)
        {
            return Fail("User is not authenticated.");
        }

        if (request.Id < 0 ||
            request.ProductId <= 0 ||
            request.Quantity <= 0)
        {
            return Fail("Invalid cart item data.");
        }

        int userId = _currentUserService.UserId.Value;

        await using var transaction =
            await _context.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // CREATE
        if (request.Id == 0)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(
                    p => p.Id == request.ProductId && !p.IsDeleted,
                    cancellationToken);

            if (product == null)
                return Fail("Product not found.");

            var cart = await _context.Carts
                .FirstOrDefaultAsync(
                    c => c.UserId == userId && !c.IsDeleted,
                    cancellationToken);

            if (cart == null)
            {
                cart = new Turabi_Ecommerce.Domain.Entities.Cart
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userId.ToString()
                };

                _context.Carts.Add(cart);
                await _context.SaveChangesAsync(cancellationToken);
            }

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(
                    ci => ci.CartId == cart.Id &&
                          ci.ProductId == request.ProductId,
                    cancellationToken);

            long newQuantity =
                (long)(existingItem is { IsDeleted: false } ? existingItem.Quantity : 0) + request.Quantity;

            if (newQuantity > product.StockQuantity)
                return Fail("Requested quantity exceeds available stock.");

            if (existingItem != null)
            {
                // The unique cart/product index also covers removed items.
                bool wasRemoved = existingItem.IsDeleted;
                existingItem.Quantity = (int)newQuantity;
                existingItem.IsDeleted = false;
                existingItem.DeletedAt = null;
                existingItem.DeletedBy = null;
                existingItem.UpdatedAt = DateTime.UtcNow;
                existingItem.UpdatedBy = userId.ToString();

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return Success(
                    existingItem.Id,
                    wasRemoved ? "Product added to cart successfully." : "Cart item quantity increased successfully.");
            }

            var newItem = new CartItem
            {
                CartId = cart.Id,
                ProductId = request.ProductId,
                Quantity = request.Quantity,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId.ToString()
            };

            _context.CartItems.Add(newItem);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Success(
                newItem.Id,
                "Product added to cart successfully.");
        }

        // EDIT
        var cartItem = await _context.CartItems
            .Include(ci => ci.Cart)
            .Include(ci => ci.Product)
            .FirstOrDefaultAsync(
                ci => ci.Id == request.Id &&
                      !ci.IsDeleted &&
                      !ci.Cart.IsDeleted &&
                      ci.Cart.UserId == userId,
                cancellationToken);

        if (cartItem == null)
            return Fail("Cart item not found.");

        if (cartItem.ProductId != request.ProductId)
        {
            return Fail(
                "ProductId cannot be changed when editing a cart item.");
        }

        if (cartItem.Product.IsDeleted)
            return Fail("Product is no longer available.");

        if (request.Quantity > cartItem.Product.StockQuantity)
        {
            return Fail("Requested quantity exceeds available stock.");
        }

        cartItem.Quantity = request.Quantity;
        cartItem.UpdatedAt = DateTime.UtcNow;
        cartItem.UpdatedBy = userId.ToString();

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Success(
            cartItem.Id,
            "Cart item updated successfully.");
    }

    private static AbstractViewModel Success(
        int id,
        string message)
    {
        return new AbstractViewModel
        {
            EntityId = id,
            Success = true,
            Message = message
        };
    }

    private static AbstractViewModel Fail(string message)
    {
        return new AbstractViewModel
        {
            Success = false,
            Message = message,
            Errors = new List<string> { message }
        };
    }
}
