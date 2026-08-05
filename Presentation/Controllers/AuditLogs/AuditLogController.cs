using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] 
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;
        private readonly ITicketService _ticketService;
        public AuditLogController(IAuditLogService auditLogService, ITicketService ticketService)
        {
            _auditLogService = auditLogService;
            _ticketService = ticketService;
        }
        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException());

        private int CurrentRoleId
        {
            get
            {
                var roleName = User.FindFirstValue(ClaimTypes.Role)
                    ?? throw new UnauthorizedAccessException();
                return roleName switch
                {
                    "Employee" => 1,
                    "IT Agent" => 2,
                    "Manager" => 3,
                    "Admin" => 4,
                    _ => throw new UnauthorizedAccessException($"Unknown role: {roleName}")
                };
            }
        }


        // get /api/AuditLog — system-wide, Admin only
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllLogs()
        {
            var logs = await _auditLogService.GetAllLogsAsync();
            return Ok(logs);
        }


        // get /api/AuditLog/ticket/5 
        [HttpGet("ticket/{ticketId}")]
        public async Task<IActionResult> GetTicketLogs(int ticketId)
        {
           
            var ticket = await _ticketService.GetTicketByIdAsync(ticketId, CurrentUserId, CurrentRoleId);
            if (ticket == null)
                return Forbid();

            var logs = await _auditLogService.GetAllLogsAsync(ticketId);
            return Ok(logs);
        }
    }
}