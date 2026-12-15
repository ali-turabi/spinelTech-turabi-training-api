using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Turabi_Ecommerce.Hubs;

[Authorize(Roles = "Admin,Customer")]
public sealed class SystemHub : Hub<ISystemClient>
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole("Admin") == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, ISystemClient.Admins, Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }
}
