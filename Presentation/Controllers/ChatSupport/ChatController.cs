using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly AppDbContext _context;

        private const int Employee = 1;
        private const int ItAgent = 2;
        private const int Manager = 3;
        private const int Admin = 4;

        public ChatController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

        private int CurrentRoleId
        {
            get
            {
                var roleName = User.FindFirstValue(ClaimTypes.Role) ?? throw new UnauthorizedAccessException();
                return roleName switch
                {
                    "Employee" => Employee,
                    "IT Agent" => ItAgent,
                    "Manager" => Manager,
                    "Admin" => Admin,
                    _ => throw new UnauthorizedAccessException($"Unknown role: {roleName}")
                };
            }
        }

        // Same visibility rule used everywhere else on tickets
        private async Task<bool> CanAccessTicketAsync(int ticketId)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
            if (ticket == null) return false;

            if (CurrentRoleId == Manager || CurrentRoleId == Admin) return true;

            var latestStatus = await _context.TicketStatuses
                .Where(ts => ts.TicketId == ticketId)
                .Include(ts => ts.Status)
                .OrderByDescending(ts => ts.Date)
                .FirstOrDefaultAsync();
            bool isClosed = latestStatus?.Status?.StatusDescription == "Closed";
            if (isClosed) return true;

            if (CurrentRoleId == Employee) return ticket.UserId == CurrentUserId;

            if (CurrentRoleId == ItAgent)
            {
                var currentAssignment = await _context.TicketUsers
                    .Where(tu => tu.TicketId == ticketId)
                    .OrderByDescending(tu => tu.Date)
                    .FirstOrDefaultAsync();
                var assignedUserId = (currentAssignment == null || currentAssignment.UserId == 0) ? (int?)null : currentAssignment.UserId;
                return assignedUserId == null || assignedUserId == CurrentUserId;
            }

            return false;
        }

        // get /api/Chat/ticket/5
        [HttpGet("ticket/{ticketId}")]
        public async Task<IActionResult> GetChatHistory(int ticketId)
        {
            if (!await CanAccessTicketAsync(ticketId))
                return Forbid();

            var messages = await _context.ChatMessages
                .Include(cm => cm.SenderUser)
                .Where(cm => cm.TicketId == ticketId)
                .OrderBy(cm => cm.SentAt)
                .Select(cm => new ChatMessageDto
                {
                    Id = cm.Id,
                    TicketId = cm.TicketId,
                    SenderUserId = cm.SenderUserId,
                    SenderName = cm.SenderUser != null ? cm.SenderUser.FullName : "Unknown",
                    MessageText = cm.MessageText,
                    SentAt = cm.SentAt
                })
                .ToListAsync();

            return Ok(messages);
        }
    }
}