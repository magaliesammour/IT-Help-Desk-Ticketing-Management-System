using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly AppDbContext _context;

        private const int Employee = 1;
        private const int ItAgent = 2;
        private const int Manager = 3;
        private const int Admin = 4;

        // Who's currently in each ticket's chat - ticketId -> (connectionId -> (userId, userName))
        // Static because a Hub instance is created fresh per method call, but presence needs to persist across calls
        private static readonly ConcurrentDictionary<int, ConcurrentDictionary<string, (int UserId, string UserName)>> _presence = new();

        // Tracks which ticket each connection joined, so OnDisconnectedAsync can clean up without the client telling 
        private static readonly ConcurrentDictionary<string, int> _connectionTicketMap = new();

        public ChatHub(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new HubException("Not authenticated"));

        private int CurrentRoleId
        {
            get
            {
                var roleName = Context.User?.FindFirstValue(ClaimTypes.Role) ?? throw new HubException("Not authenticated");
                return roleName switch
                {
                    "Employee" => Employee,
                    "IT Agent" => ItAgent,
                    "Manager" => Manager,
                    "Admin" => Admin,
                    _ => throw new HubException("Unknown role")
                };
            }
        }

        private static string GroupName(int ticketId) => $"chat-ticket-{ticketId}";

        // Same visibility rule as the ticket detail endpoint: Employee must own it,
        // IT Agent must be unassigned-or-assigned-to-them, Manager/Admin see all,
        // Closed tickets are visible to everyone
        private async Task<bool> CanAccessTicketAsync(int ticketId, int userId, int roleId)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
            if (ticket == null) return false;

            if (roleId == Manager || roleId == Admin) return true;

            var latestStatus = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderByDescending(ts => ts.Date)
                .FirstOrDefaultAsync();
            bool isClosed = latestStatus?.Status?.StatusDescription == "Closed";
            if (isClosed) return true;

            if (roleId == Employee) return ticket.UserId == userId;

            if (roleId == ItAgent)
            {
                var currentAssignment = await _context.TicketUsers
                    .Where(tu => tu.TicketId == ticketId)
                    .OrderByDescending(tu => tu.Date)
                    .FirstOrDefaultAsync();
                var assignedUserId = (currentAssignment == null || currentAssignment.UserId == 0) ? (int?)null : currentAssignment.UserId;
                return assignedUserId == null || assignedUserId == userId;
            }

            return false;
        }

        public async Task JoinTicketChat(int ticketId)
        {
            if (!await CanAccessTicketAsync(ticketId, CurrentUserId, CurrentRoleId))
                throw new HubException("You don't have access to this ticket's chat.");

            var user = await _context.Users.FindAsync(CurrentUserId);
            var userName = user?.FullName ?? "Unknown";

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(ticketId));

            var ticketPresence = _presence.GetOrAdd(ticketId, _ => new ConcurrentDictionary<string, (int, string)>());
            ticketPresence[Context.ConnectionId] = (CurrentUserId, userName);
            _connectionTicketMap[Context.ConnectionId] = ticketId;

            await BroadcastPresence(ticketId);
        }

        public async Task LeaveTicketChat(int ticketId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(ticketId));

            if (_presence.TryGetValue(ticketId, out var ticketPresence))
            {
                ticketPresence.TryRemove(Context.ConnectionId, out _);
            }
            _connectionTicketMap.TryRemove(Context.ConnectionId, out _);

            await BroadcastPresence(ticketId);
        }

        public async Task SendMessage(int ticketId, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            if (!await CanAccessTicketAsync(ticketId, CurrentUserId, CurrentRoleId))
                throw new HubException("You don't have access to this ticket's chat.");

            var message = new ChatMessage
            {
                TicketId = ticketId,
                SenderUserId = CurrentUserId,
                MessageText = text.Trim(),
                SentAt = DateTime.UtcNow
            };

            _context.ChatMessages.Add(message);
            await _context.SaveChangesAsync();

            var user = await _context.Users.FindAsync(CurrentUserId);

            var dto = new ChatMessageDto
            {
                Id = message.Id,
                TicketId = ticketId,
                SenderUserId = CurrentUserId,
                SenderName = user?.FullName ?? "Unknown",
                MessageText = message.MessageText,
                SentAt = message.SentAt
            };

            await Clients.Group(GroupName(ticketId)).SendAsync("ReceiveMessage", dto);
        }

        // Broadcasts to everyone else in the chat that this user is typing 
        public async Task Typing(int ticketId)
        {
            var user = await _context.Users.FindAsync(CurrentUserId);
            await Clients.OthersInGroup(GroupName(ticketId)).SendAsync("UserTyping", user?.FullName ?? "Someone");
        }

        private async Task BroadcastPresence(int ticketId)
        {
            var names = _presence.TryGetValue(ticketId, out var ticketPresence)
                ? ticketPresence.Values.Select(v => v.UserName).Distinct().ToList()
                : new List<string>();

            await Clients.Group(GroupName(ticketId)).SendAsync("PresenceUpdate", names);
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (_connectionTicketMap.TryRemove(Context.ConnectionId, out var ticketId))
            {
                if (_presence.TryGetValue(ticketId, out var ticketPresence))
                {
                    ticketPresence.TryRemove(Context.ConnectionId, out _);
                }
                await BroadcastPresence(ticketId);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}