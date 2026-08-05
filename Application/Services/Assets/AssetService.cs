using Microsoft.EntityFrameworkCore;
using ItHelpDesk.Application.DTOs;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Domain.Entities;
using ItHelpDesk.Infrastructure.Data;

namespace ItHelpDesk.Application.Services
{
    public class AssetService : IAssetService
    {
        private readonly AppDbContext _context;
        private readonly IAuditLogService _auditLogService;

        public AssetService(AppDbContext context, IAuditLogService auditLogService)
        {
            _context = context;
            _auditLogService = auditLogService;
        }

        /* Converts a raw Asset entity into the DTO the frontend actually consumes.
         Separated out because almost every method below needs to return this
        same shape, so this avoids repeating the mapping logic everywhere.
         Also does the extra lookup to turn AssignedToUserId (just a number)
        into AssignedToUserName (an actual readable name) for display*/
        private async Task<AssetDto> MapToDto(Asset asset)
        {
            string? assignedName = null;
            if (asset.AssignedToUserId.HasValue)
            {
                var user = await _context.Users.FindAsync(asset.AssignedToUserId.Value);
                assignedName = user?.FullName;
            }

            return new AssetDto
            {
                Id = asset.Id,
                AssetTag = asset.AssetTag,
                AssetName = asset.AssetName,
                AssetType = asset.AssetType,
                SerialNumber = asset.SerialNumber,
                Status = asset.Status,
                PurchaseDate = asset.PurchaseDate,
                AssignedToUserId = asset.AssignedToUserId,
                AssignedToUserName = assignedName,
                CreatedAt = asset.CreatedAt
            };
        }


        // Returns every asset in the system, sorted alphabetically by tag.
        public async Task<List<AssetDto>> GetAllAssetsAsync()
        {
            var assets = await _context.Assets.OrderBy(a => a.AssetTag).ToListAsync();
            var result = new List<AssetDto>();
            foreach (var a in assets)
                result.Add(await MapToDto(a));
            return result;
        }


        // Fetches one asset by its database Id.
        // Returns null if nothing matches
        public async Task<AssetDto?> GetAssetByIdAsync(int id)
        {
            var asset = await _context.Assets.FindAsync(id);
            return asset == null ? null : await MapToDto(asset);
        }


        // Fetches one asset by its human-readable tag 
        public async Task<AssetDto?> GetAssetByTagAsync(string assetTag)
        {
            var asset = await _context.Assets.FirstOrDefaultAsync(a => a.AssetTag == assetTag);
            return asset == null ? null : await MapToDto(asset);
        }



        // Creates a brand-new asset record.
        // Every new asset always starts with Status = "In Storage" 
        public async Task<AssetDto> CreateAssetAsync(CreateAssetDto dto, int currentUserId)
        {
            var asset = new Asset
            {
                AssetTag = dto.AssetTag.Trim(),
                AssetName = dto.AssetName.Trim(),
                AssetType = dto.AssetType.Trim(),
                SerialNumber = dto.SerialNumber?.Trim(),
                Status = "In Storage",
                PurchaseDate = dto.PurchaseDate,
                CreatedAt = DateTime.UtcNow
            };

            _context.Assets.Add(asset);
            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "AssetCreated",
                entityType: "Asset",
                entityId: asset.Id,
                ticketId: null,
                details: $"Asset created: \"{asset.AssetTag} — {asset.AssetName}\"",
                performedByUserId: currentUserId
            );

            return await MapToDto(asset);
        }


        // Updates an existing asset's editable fields
        public async Task<bool> UpdateAssetAsync(int id, UpdateAssetDto dto, int currentUserId)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return false;

            asset.AssetName = dto.AssetName.Trim();
            asset.AssetType = dto.AssetType.Trim();
            asset.SerialNumber = dto.SerialNumber?.Trim();
            asset.Status = dto.Status;
            asset.PurchaseDate = dto.PurchaseDate;

            await _context.SaveChangesAsync();

            await _auditLogService.LogAsync(
                action: "AssetUpdated",
                entityType: "Asset",
                entityId: asset.Id,
                ticketId: null,
                details: $"Asset updated: \"{asset.AssetTag}\"",
                performedByUserId: currentUserId
            );

            return true;
        }


        // Assigns an asset to a user
        public async Task<bool> AssignAssetAsync(int id, AssignAssetDto dto, int currentUserId)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return false;

            asset.AssignedToUserId = dto.UserId;

            await _context.SaveChangesAsync();

            string details;
            if (dto.UserId.HasValue)
            {
                var user = await _context.Users.FindAsync(dto.UserId.Value);
                details = $"Asset {asset.AssetTag} assigned to {user?.FullName ?? "unknown user"}";
            }
            else
            {
                details = $"Asset {asset.AssetTag} unassigned";
            }

            await _auditLogService.LogAsync(
                action: "AssetAssigned",
                entityType: "Asset",
                entityId: asset.Id,
                ticketId: null,
                details: details,
                performedByUserId: currentUserId
            );

            return true;
        }

        // Permanently deletes an asset from the database.
        public async Task<bool> DeleteAssetAsync(int id, int currentUserId)
        {
            var asset = await _context.Assets.FindAsync(id);
            if (asset == null) return false;

            var tag = asset.AssetTag;

            await _auditLogService.LogAsync(
                action: "AssetDeleted",
                entityType: "Asset",
                entityId: id,
                ticketId: null,
                details: $"Asset deleted: \"{tag}\"",
                performedByUserId: currentUserId
            );

            _context.Assets.Remove(asset);
            await _context.SaveChangesAsync();
            return true;
        }

        // Returns every ticket that has been linked to this specific asset
        // (via Ticket.AssetId)
        public async Task<List<AssetTicketHistoryDto>> GetAssetTicketHistoryAsync(int assetId)
        {
            var tickets = await _context.Tickets
                .Where(t => t.AssetId == assetId)
                .OrderByDescending(t => t.TicketDate)
                .ToListAsync();

            var ticketIds = tickets.Select(t => t.Id).ToList();

            var allStatuses = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();

            var statusLookup = allStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            return tickets.Select(t =>
            {
                statusLookup.TryGetValue(t.Id, out var status);
                return new AssetTicketHistoryDto
                {
                    TicketId = t.Id,
                    TicketDescription = t.TicketDescription,
                    CurrentStatusDescription = status?.Status?.StatusDescription ?? "Unknown",
                    TicketDate = t.TicketDate
                };
            }).ToList();
        }
    }
}