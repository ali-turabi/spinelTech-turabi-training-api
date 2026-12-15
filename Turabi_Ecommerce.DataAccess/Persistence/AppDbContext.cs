using Turabi_Ecommerce.Application.Common.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Domain.Common;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.DataAccess.Persistence;

public class AppDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUserService _currentUserService;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ICurrentUserService currentUserService)
        : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<User> Users { get; set; } = null!;

    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationReceipt> NotificationReceipts => Set<NotificationReceipt>();

    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<SystemLookup> SystemLookups => Set<SystemLookup>();

    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        ChangeTracker.DetectChanges();

        var now = DateTime.UtcNow;

        var userId = _currentUserService.UserId?.ToString();

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    {
                        entry.Entity.CreatedAt = now;
                        entry.Entity.CreatedBy = userId;
                        entry.Entity.IsDeleted = false;

                        break;
                    }

                case EntityState.Modified:
                    {
                        // Preserve original creation information
                        entry.Property(x => x.CreatedAt).IsModified = false;
                        entry.Property(x => x.CreatedBy).IsModified = false;

                        // Update audit information
                        entry.Entity.UpdatedAt = now;
                        entry.Entity.UpdatedBy = userId;

                        // Detect soft delete
                        var isDeletedProperty =
                            entry.Property(x => x.IsDeleted);

                        if (isDeletedProperty.IsModified
                            && isDeletedProperty.OriginalValue == false
                            && isDeletedProperty.CurrentValue == true)
                        {
                            entry.Entity.DeletedAt = now;
                            entry.Entity.DeletedBy = userId;
                        }

                        break;
                    }
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
    public Task<bool> TryAcquireNotificationReadLockAsync(int userId, CancellationToken cancellationToken)
        => TryAcquireTransactionLockAsync($"Turabi.NotificationRead.{userId}", 5000, cancellationToken);

    public Task<bool> TryAcquireInventoryCheckLockAsync(CancellationToken cancellationToken)
        => TryAcquireTransactionLockAsync("Turabi.InventoryCheck", 0, cancellationToken);

    public Task<bool> TryAcquireImageLockAsync(ImageFolder folder, int id, CancellationToken cancellationToken)
        => TryAcquireTransactionLockAsync($"Turabi.Image.{folder}.{id}", 5000, cancellationToken);

    private async Task<bool> TryAcquireTransactionLockAsync(string resource, int timeout, CancellationToken cancellationToken)
    {
        var transaction = Database.CurrentTransaction
            ?? throw new InvalidOperationException("A database transaction is required.");
        await using var command = Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = @resource, @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = @timeout;
            SELECT @result;
            """;
        var resourceParameter = command.CreateParameter();
        resourceParameter.ParameterName = "@resource";
        resourceParameter.Value = resource;
        command.Parameters.Add(resourceParameter);
        var timeoutParameter = command.CreateParameter();
        timeoutParameter.ParameterName = "@timeout";
        timeoutParameter.Value = timeout;
        command.Parameters.Add(timeoutParameter);
        var result = (int)(await command.ExecuteScalarAsync(cancellationToken)
            ?? throw new InvalidOperationException("Transaction lock did not return a result."));
        return result switch
        {
            >= 0 => true,
            -1 => false,
            _ => throw new InvalidOperationException($"Transaction lock failed with result {result}.")
        };
    }


    public Task<IDbContextTransaction> BeginTransactionAsync(
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken = default)
    {
        return Database.BeginTransactionAsync(
            isolationLevel,
            cancellationToken);
    }
}
