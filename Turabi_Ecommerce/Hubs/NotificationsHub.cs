using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Turabi_Ecommerce.Hubs.Clients;

namespace Turabi_Ecommerce.Hubs;

[Authorize(Roles = "Admin,Customer")]
public sealed class NotificationsHub : Hub<INotificationsClient>
{
    internal static string SessionGroupName(Guid id) => $"session:{id:N}";

    internal static string ProtectedSessionGroupName(Guid id, string role) =>
        $"{SessionGroupName(id)}:{role.ToUpperInvariant()}";

    public override async Task OnConnectedAsync()
    {
        if (!int.TryParse(Context.User?.FindFirst("sub")?.Value, out _) ||
            !Guid.TryParse(Context.User?.FindFirst("sid")?.Value, out var sessionId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, SessionGroupName(sessionId), Context.ConnectionAborted);
        var role = Context.User!.IsInRole("Admin") ? "Admin" : "Customer";
        await Groups.AddToGroupAsync(Context.ConnectionId, ProtectedSessionGroupName(sessionId, role), Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
}
