using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PriorityController : ControllerBase
    {
        private readonly IPriorityService _priorityService;

        public PriorityController(IPriorityService priorityService)
        {
            _priorityService = priorityService;
        }

        // get /api/Priority
        [HttpGet]
        public async Task<IActionResult> GetPriorities()
        {
            var priorities = await _priorityService.GetAllPrioritiesAsync();
            return Ok(priorities);
        }

        // get /api/Priority/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPriorityById(int id)
        {
            var priority = await _priorityService.GetPriorityByIdAsync(id);
            if (priority == null)
                return NotFound(new { message = "Priority not found." });

            return Ok(priority);
        }

        // post /api/Priority
        [HttpPost]
        public async Task<IActionResult> CreatePriority([FromBody] CreatePriorityDto dto)
        {
            var created = await _priorityService.CreatePriorityAsync(dto);
            return CreatedAtAction(nameof(GetPriorityById), new { id = created.Id }, created);
        }

        // put /api/Priority/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdatePriority(int id, [FromBody] UpdatePriorityDto dto)
        {
            var success = await _priorityService.UpdatePriorityAsync(id, dto);
            if (!success)
                return NotFound(new { message = "Priority not found." });

            return NoContent();
        }

        // delete /api/Priority/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePriority(int id)
        {
            var success = await _priorityService.DeletePriorityAsync(id);
            if (!success)
                return NotFound(new { message = "Priority not found." });

            return NoContent();
        }
    }
}