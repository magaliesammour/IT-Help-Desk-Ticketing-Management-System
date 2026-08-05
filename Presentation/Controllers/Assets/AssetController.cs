using ItHelpDesk.Application.DTOs;
using ItHelpDesk.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ItHelpDesk.Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AssetController : ControllerBase
    {
        private readonly IAssetService _assetService;

        public AssetController(IAssetService assetService)
        {
            _assetService = assetService;
        }

        private int CurrentUserId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException());

        // get /api/Asset — any logged-in user can view the list
        [HttpGet]
        public async Task<IActionResult> GetAllAssets()
        {
            var assets = await _assetService.GetAllAssetsAsync();
            return Ok(assets);
        }

        // get /api/Asset/by id 
        [HttpGet("{id}")]
        public async Task<IActionResult> GetAssetById(int id)
        {
            var asset = await _assetService.GetAssetByIdAsync(id);
            if (asset == null) return NotFound(new { message = "Asset not found." });
            return Ok(asset);
        }

        // get /api/Asset/tag/LAP-0042 — used by QR code scans
        [HttpGet("tag/{assetTag}")]
        public async Task<IActionResult> GetAssetByTag(string assetTag)
        {
            var asset = await _assetService.GetAssetByTagAsync(assetTag);
            if (asset == null) return NotFound(new { message = "Asset not found." });
            return Ok(asset);
        }

        // get /api/Asset/5/tickets
        [HttpGet("{id}/tickets")]
        public async Task<IActionResult> GetAssetTicketHistory(int id)
        {
            var history = await _assetService.GetAssetTicketHistoryAsync(id);
            return Ok(history);
        }

        // post /api/Asset — Admin only
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateAsset([FromBody] CreateAssetDto dto)
        {
            var created = await _assetService.CreateAssetAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetAssetById), new { id = created.Id }, created);
        }

        // put /api/Asset/5 — Admin only
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateAsset(int id, [FromBody] UpdateAssetDto dto)
        {
            var success = await _assetService.UpdateAssetAsync(id, dto, CurrentUserId);
            if (!success) return NotFound(new { message = "Asset not found." });
            return NoContent();
        }

        // put /api/Asset/5/assign — Admin only
        [HttpPut("{id}/assign")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignAsset(int id, [FromBody] AssignAssetDto dto)
        {
            var success = await _assetService.AssignAssetAsync(id, dto, CurrentUserId);
            if (!success) return NotFound(new { message = "Asset not found." });
            return NoContent();
        }

        // delete /api/Asset/5 — Admin only
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteAsset(int id)
        {
            var success = await _assetService.DeleteAssetAsync(id, CurrentUserId);
            if (!success) return NotFound(new { message = "Asset not found." });
            return NoContent();
        }
    }
}