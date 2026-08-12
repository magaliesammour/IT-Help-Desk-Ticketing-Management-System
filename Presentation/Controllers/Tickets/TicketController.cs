using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;




namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // must be logged in order to execute every action in this controller
    public class TicketController : ControllerBase
    {
        private readonly ITicketService _ticketService;

        public TicketController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }


        // Pulls the logged-in user's Id and RoleId out of the JWT token.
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


        [HttpGet]
        public async Task<IActionResult> GetTickets([FromQuery] TicketFilterDto filter)
        {
            var tickets = await _ticketService.GetFilteredTicketsAsync(filter, CurrentUserId, CurrentRoleId);
            return Ok(tickets);
        }


        [HttpGet("{id}")]
        public async Task<IActionResult> GetTicketById(int id)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(id, CurrentUserId, CurrentRoleId);
            if (ticket == null)
                return NotFound(new { message = "Ticket not found." });

            return Ok(ticket);
        }

        // post /api/Ticket
        [HttpPost]
        public async Task<IActionResult> CreateTicket([FromBody] CreateTicketDto dto)
        {
            try
            {
                var created = await _ticketService.CreateTicketAsync(dto, CurrentUserId, CurrentRoleId);
                return CreatedAtAction(nameof(GetTicketById), new { id = created.Id }, created);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        // put /api/Ticket/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTicket(int id, [FromBody] UpdateTicketDto dto)
        {
            var success = await _ticketService.UpdateTicketAsync(id, dto, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }

        // put /api/Ticket/5/status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> ChangeStatus(int id, [FromBody] ChangeStatusDto dto)
        {
            var success = await _ticketService.ChangeStatusAsync(id, dto, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }



        // put /api/Ticket/5/priority
        [HttpPut("{id}/priority")]
        public async Task<IActionResult> ChangePriority(int id, [FromBody] ChangePriorityDto dto)
        {
            var success = await _ticketService.ChangePriorityAsync(id, dto, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }

        // put /api/Ticket/5/assign
        [HttpPut("{id}/assign")]
        public async Task<IActionResult> AssignTicket(int id, [FromBody] AssignTicketDto dto)
        {
            var success = await _ticketService.AssignTicketAsync(id, dto, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }

        // delete /api/Ticket/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTicket(int id)
        {
            var success = await _ticketService.DeleteTicketAsync(id, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }

        // get /api/Ticket/my-dashboard
        [HttpGet("my-dashboard")]
        public async Task<IActionResult> GetMyDashboard()
        {
            var dashboard = await _ticketService.GetEmployeeDashboardAsync(CurrentUserId);
            return Ok(dashboard);
        }

        // get /api/Ticket/agent-dashboard
        [HttpGet("agent-dashboard")]
        public async Task<IActionResult> GetAgentDashboard()
        {
            var dashboard = await _ticketService.GetItAgentDashboardAsync(CurrentUserId);
            return Ok(dashboard);
        }

        // get /api/Ticket/manager-dashboard
        [HttpGet("manager-dashboard")]
        public async Task<IActionResult> GetManagerDashboard()
        {
            var dashboard = await _ticketService.GetManagerDashboardAsync();
            return Ok(dashboard);
        }

        // post /api/Ticket/5/comments
        [HttpPost("{id}/comments")]
        public async Task<IActionResult> AddComment(int id, [FromBody] AddCommentDto dto)
        {
            var success = await _ticketService.AddCommentAsync(id, dto, CurrentUserId, CurrentRoleId);
            if (!success)
                return BadRequest(new { message = "Could not add comment." });

            return NoContent();
        }

        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetTicketHistory(int id)
        {
            var history = await _ticketService.GetTicketHistoryAsync(id, CurrentUserId, CurrentRoleId);
            if (history == null)
                return Forbid();

            return Ok(history);
        }

        // put /api/Ticket/5/unassign
        [HttpPut("{id}/unassign")]
        public async Task<IActionResult> UnassignTicket(int id)
        {
            var success = await _ticketService.UnassignTicketAsync(id, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }

        // get /api/Ticket/admin-dashboard
        [HttpGet("admin-dashboard")]
        public async Task<IActionResult> GetAdminDashboard()
        {
            var dashboard = await _ticketService.GetAdminDashboardAsync();
            return Ok(dashboard);
        }



    }
}