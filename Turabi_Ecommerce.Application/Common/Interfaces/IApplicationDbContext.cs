using Turabi_Ecommerce.Application.Common.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Turabi_Ecommerce.Domain.Entities;
using System.Data;
namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }

    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationReceipt> NotificationReceipts { get; }

    DbSet<Order> Orders { get; }

    DbSet<OrderItem> OrderItems { get; }
    DbSet<Cart> Carts { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<SystemLookup> SystemLookups { get; }

    DbSet<EmailMessage> EmailMessages { get; }
    Task<bool> TryAcquireImageLockAsync(ImageFolder folder, int id, CancellationToken cancellationToken);
    Task<bool> TryAcquireNotificationReadLockAsync(int userId, CancellationToken cancellationToken);
    Task<bool> TryAcquireInventoryCheckLockAsync(CancellationToken cancellationToken);
    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(
    IsolationLevel isolationLevel,
    CancellationToken cancellationToken = default);
}
