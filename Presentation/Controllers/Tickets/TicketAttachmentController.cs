using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ItHelpDesk.Application.Interfaces.Tickets;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // must be logged in order to execute every action in this controller
    public class TicketAttachmentController : ControllerBase
    {
        private readonly ITicketAttachmentService _attachmentService;

        public TicketAttachmentController(ITicketAttachmentService attachmentService)
        {
            _attachmentService = attachmentService;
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

        // post /api/TicketAttachment/ticket/5
        [HttpPost("ticket/{ticketId}")]
        public async Task<IActionResult> UploadToTicket(int ticketId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file was provided." });

            try
            {
                var result = await _attachmentService.UploadToTicketAsync(ticketId, file, CurrentUserId, CurrentRoleId);
                if (result == null)
                    return Forbid();

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // post /api/TicketAttachment/comment/5
        [HttpPost("comment/{commentId}")]
        public async Task<IActionResult> UploadToComment(int commentId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file was provided." });

            try
            {
                var result = await _attachmentService.UploadToCommentAsync(commentId, file, CurrentUserId, CurrentRoleId);
                if (result == null)
                    return Forbid();

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // get /api/TicketAttachment/ticket/5
        [HttpGet("ticket/{ticketId}")]
        public async Task<IActionResult> GetAttachmentsForTicket(int ticketId)
        {
            var attachments = await _attachmentService.GetAttachmentsForTicketAsync(ticketId, CurrentUserId, CurrentRoleId);
            return Ok(attachments);
        }

        // get /api/TicketAttachment/download/5
        [HttpGet("download/{id}")]
        public async Task<IActionResult> Download(int id)
        {
            var result = await _attachmentService.DownloadAttachmentAsync(id, CurrentUserId, CurrentRoleId);
            if (result == null)
                return NotFound(new { message = "Attachment not found." });

            return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
        }

        // delete /api/TicketAttachment/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _attachmentService.DeleteAttachmentAsync(id, CurrentUserId, CurrentRoleId);
            if (!success)
                return Forbid();

            return NoContent();
        }
    }
}