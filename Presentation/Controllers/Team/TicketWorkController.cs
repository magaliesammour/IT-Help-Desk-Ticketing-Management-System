using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Application.Services.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketWorkController : ControllerBase
    {
        private readonly ITicketWorkService _workService;

        public TicketWorkController(ITicketWorkService workService)
        {
            _workService = workService;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

        // get /api/TicketWork/5/log
        [HttpGet("{ticketId}/log")]
        public async Task<IActionResult> GetWorkLog(int ticketId)
        {
            var log = await _workService.GetWorkLogAsync(ticketId);
            return Ok(log);
        }

        // post /api/TicketWork/5/start
        [HttpPost("{ticketId}/start")]
        public async Task<IActionResult> StartWork(int ticketId)
        {
            var error = await _workService.StartWorkAsync(ticketId, CurrentUserId);
            if (error != null) return BadRequest(new { message = error });
            return NoContent();
        }

        // post /api/TicketWork/5/pause
        [HttpPost("{ticketId}/pause")]
        public async Task<IActionResult> PauseWork(int ticketId, [FromBody] PauseWorkDto dto)
        {
            var error = await _workService.PauseWorkAsync(ticketId, dto, CurrentUserId);
            if (error != null) return BadRequest(new { message = error });
            return NoContent();
        }

        // post /api/TicketWork/5/finish-handoff
        [HttpPost("{ticketId}/finish-handoff")]
        public async Task<IActionResult> FinishAndHandOff(int ticketId, [FromBody] FinishAndHandOffDto dto)
        {
            var error = await _workService.FinishAndHandOffAsync(ticketId, dto, CurrentUserId);
            if (error != null) return BadRequest(new { message = error });
            return NoContent();
        }

        // post /api/TicketWork/5/team-complete
        [HttpPost("{ticketId}/team-complete")]
        public async Task<IActionResult> TeamComplete(int ticketId, [FromBody] TeamCompleteDto dto)
        {
            var error = await _workService.TeamCompleteAsync(ticketId, dto, CurrentUserId);
            if (error != null) return BadRequest(new { message = error });
            return NoContent();
        }


        [HttpPost("{ticketId}/finish-solo")]
        public async Task<IActionResult> FinishSolo(int ticketId, [FromBody] FinishSoloDto dto)
        {
            var error = await _workService.FinishWorkSingleAsync(ticketId, dto.Reason, CurrentUserId);
            if (error != null) return BadRequest(new { message = error });
            return NoContent();
        }


        [HttpPost("{ticketId}/assign-team")]
        public async Task<IActionResult> AssignToTeam(int ticketId, [FromBody] AssignTeamRequestDto dto)
        {
            var roleName = User.FindFirstValue(ClaimTypes.Role);
            int roleId = roleName switch { "Employee" => 1, "IT Agent" => 2, "Manager" => 3, "Admin" => 4, _ => 0 };
            var error = await _workService.AssignToTeamAsync(ticketId, dto.TeamId, CurrentUserId, roleId);
            if (error != null) return BadRequest(new { message = error });
            return NoContent();
        }




        // get /api/TicketWork/agent-activity - Admin/Manager only
        [HttpGet("agent-activity")]
        public async Task<IActionResult> GetAllAgentActivity()
        {
            var roleName = User.FindFirstValue(ClaimTypes.Role);
            if (roleName != "Admin") return Forbid();

            var activity = await _workService.GetAllAgentActivityAsync();
            return Ok(activity);
        }
    }
}