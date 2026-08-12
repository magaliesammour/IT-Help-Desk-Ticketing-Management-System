using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        // Every connected user joins a group named after their own user ID,
        // so the server can push a notification to exactly one person
        // (or all of that person's open devices) without broadcasting to everyone.
        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, GroupNameForUser(userId));
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupNameForUser(userId));
            }

            await base.OnDisconnectedAsync(exception);
        }

        public static string GroupNameForUser(string userId) => $"user-{userId}";
        public static string GroupNameForUser(int userId) => $"user-{userId}";
    }
}