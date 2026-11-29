using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace IrajeGuard;

[Authorize(Policy = "PamUser")]
public class MonitoringHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole("SuperAdmin") == true)
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                "admins"
            );
        }

        await base.OnConnectedAsync();
    }
}