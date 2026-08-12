using ItHelpDesk.Application.Interfaces.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;

        private const int Manager = 3;
        private const int Admin = 4;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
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

        // get /api/Report/data
        [HttpGet("data")]
        public async Task<IActionResult> GetReportsData()
        {
            if (CurrentRoleId != Manager && CurrentRoleId != Admin)
                return Forbid();

            var data = await _reportService.GetReportsDataAsync();
            return Ok(data);
        }
    }
}