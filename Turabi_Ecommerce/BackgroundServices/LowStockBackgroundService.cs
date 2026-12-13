using Turabi_Ecommerce.Application.Features.Inventory.Check.Commands;
using MediatR;
using Turabi_Ecommerce.Application.Features.Notifications;

namespace Turabi_Ecommerce.BackgroundServices;

public sealed class LowStockBackgroundService(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<LowStockBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(
            Math.Clamp(config.GetValue("Inventory:CheckIntervalSeconds", 60), 1, 86400)));
        try
        {
            do
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CheckInventory(), stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Inventory stock check failed; the next scheduled check will retry");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
