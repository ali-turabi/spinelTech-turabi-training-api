using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Turabi_Ecommerce.Hubs.Clients;

namespace Turabi_Ecommerce.Hubs;

[Authorize(Roles = "Admin")]
public class OrdersHub : Hub<IOrdersClient>
{
    public override async Task OnConnectedAsync()
    {
        if (!int.TryParse(Context.User?.FindFirst("sub")?.Value, out _) ||
            !Guid.TryParse(Context.User?.FindFirst("sid")?.Value, out var sessionId))
        {
            Context.Abort();
            return;
        }

        var role = Context.User!.IsInRole("Admin") ? "Admin" : "Customer";
        await Groups.AddToGroupAsync(Context.ConnectionId, NotificationsHub.ProtectedSessionGroupName(sessionId, role), Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
}
