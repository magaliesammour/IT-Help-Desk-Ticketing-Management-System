using ItHelpDesk.Application.DTOs.User;
using ItHelpDesk.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ItHelpDesk.Presentation.Controllers.Authorization
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        //Get: /api/users
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        //Get: /api/users/pending
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingUsers()
        {
            var pending = await _userService.GetPendingUsersAsync();
            return Ok(pending);
        }

        //Post: /api/users/{id}/approve
        [HttpPost("{id}/approve")]
        public async Task<IActionResult> ApproveUser(int id, [FromBody] ApproveUserRequestDto request)
        {
            var adminId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

            try
            {
                await _userService.ApproveUserAsync(id, request.RoleId, adminId);
                return Ok(new { message = "User approved." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        //Post: /api/users/{id}/reject
        [HttpPost("{id}/reject")]
        public async Task<IActionResult> RejectUser(int id)
        {
            var adminId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

            try
            {
                await _userService.RejectUserAsync(id, adminId);
                return Ok(new { message = "User rejected." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}