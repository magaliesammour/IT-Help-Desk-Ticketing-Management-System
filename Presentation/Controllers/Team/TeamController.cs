using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TeamController : ControllerBase
    {
        private readonly ITeamService _teamService;

        private const int Manager = 3;
        private const int Admin = 4;

        public TeamController(ITeamService teamService)
        {
            _teamService = teamService;
        }

        private int CurrentRoleId
        {
            get
            {
                var roleName = User.FindFirstValue(ClaimTypes.Role) ?? throw new UnauthorizedAccessException();
                return roleName switch
                {
                    "Employee" => 1,
                    "IT Agent" => 2,
                    "Manager" => Manager,
                    "Admin" => Admin,
                    _ => throw new UnauthorizedAccessException($"Unknown role: {roleName}")
                };
            }
        }

        private bool CanManageTeams => CurrentRoleId == Manager || CurrentRoleId == Admin;

        // get /api/Team - anyone logged in (Employees need this list to pick a team when creating a ticket)
        [HttpGet]
        public async Task<IActionResult> GetAllTeams()
        {
            var teams = await _teamService.GetAllTeamsAsync();
            return Ok(teams);
        }

        // get /api/Team/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTeamById(int id)
        {
            var team = await _teamService.GetTeamByIdAsync(id);
            if (team == null) return NotFound(new { message = "Team not found." });
            return Ok(team);
        }

        // post /api/Team - Admin/Manager only
        [HttpPost]
        public async Task<IActionResult> CreateTeam([FromBody] CreateTeamDto dto)
        {
            if (!CanManageTeams) return Forbid();
            if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest(new { message = "Team name is required." });

            var team = await _teamService.CreateTeamAsync(dto);
            return CreatedAtAction(nameof(GetTeamById), new { id = team.Id }, team);
        }

        // post /api/Team/5/members
        [HttpPost("{id}/members")]
        public async Task<IActionResult> AddMember(int id, [FromBody] AddTeamMemberDto dto)
        {
            if (!CanManageTeams) return Forbid();

            var success = await _teamService.AddMemberAsync(id, dto);
            if (!success) return BadRequest(new { message = "Couldn't add that member (team not found, or they're already on the team)." });

            return NoContent();
        }

        // delete /api/Team/5/members/12
        [HttpDelete("{id}/members/{userId}")]
        public async Task<IActionResult> RemoveMember(int id, int userId)
        {
            if (!CanManageTeams) return Forbid();

            var success = await _teamService.RemoveMemberAsync(id, userId);
            if (!success) return NotFound(new { message = "That person isn't on this team." });

            return NoContent();
        }

        // put /api/Team/5/leader/12
        [HttpPut("{id}/leader/{userId}")]
        public async Task<IActionResult> SetLeader(int id, int userId)
        {
            if (!CanManageTeams) return Forbid();

            var success = await _teamService.SetLeaderAsync(id, userId);
            if (!success) return BadRequest(new { message = "That person needs to already be a team member before they can be made leader." });

            return NoContent();
        }

        // delete /api/Team/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTeam(int id)
        {
            if (!CanManageTeams) return Forbid();

            var success = await _teamService.DeleteTeamAsync(id);
            if (!success) return NotFound(new { message = "Team not found." });

            return NoContent();
        }
        // get /api/Team/5/analytics - Admin/Manager only
        [HttpGet("{id}/analytics")]
        public async Task<IActionResult> GetTeamAnalytics(int id, [FromServices] ITicketWorkService workService)
        {
            if (!CanManageTeams) return Forbid();

            var analytics = await workService.GetTeamAnalyticsAsync(id);
            if (analytics == null) return NotFound(new { message = "Team not found." });

            return Ok(analytics);
        }
    }
}