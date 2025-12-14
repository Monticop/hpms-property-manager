using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace HPMS
{
    public class DashboardHub : Hub
    {
        // Send a general update to all connected clients
        public async Task SendUpdate(string message)
        {
            await Clients.All.SendAsync("ReceiveUpdate", message);
        }

        // Optionally, send update to specific role
        public async Task SendRoleUpdate(string role, string message)
        {
            await Clients.Group(role).SendAsync("ReceiveUpdate", message);
        }

        public override async Task OnConnectedAsync()
        {
            var user = Context.User;
            if (user != null)
            {
                // Add user to their role group
                var roles = await Task.Run(() => user.Claims
                    .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
                    .Select(c => c.Value));

                foreach (var role in roles)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, role);
                }
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var user = Context.User;
            if (user != null)
            {
                var roles = await Task.Run(() => user.Claims
                    .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role)
                    .Select(c => c.Value));

                foreach (var role in roles)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, role);
                }
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
