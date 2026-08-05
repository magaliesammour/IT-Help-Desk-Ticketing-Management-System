using ItHelpDesk.Application.DTOs;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Domain.Entities;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services
{
    
    public class AuditLogService : IAuditLogService
    {
        private readonly AppDbContext _context;

        public AuditLogService(AppDbContext context)
        {
            _context = context;
        }


        // Writes a single audit log entry.
        public async Task LogAsync(string action, string entityType, int? entityId, int? ticketId, string details, int performedByUserId)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                TicketId = ticketId,
                Details = details,
                PerformedByUserId = performedByUserId,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }


        // Retrieves audit log entries, most recent first.
        public async Task<List<AuditLogDto>> GetAllLogsAsync(int? ticketId = null)
        {
            var query = _context.AuditLogs.AsQueryable();
            if (ticketId.HasValue)
            {
                query = query.Where(a => a.TicketId == ticketId.Value);
            }

            var logs = await query
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();



            // Log entries only store PerformedByUserId 
            var userIds = logs.Select(l => l.PerformedByUserId).Distinct().ToList();
            var users = await _context.Users
                .Include(u => u.Role)
                .Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u);


            // Map each raw log entry to its DTO
            return logs.Select(l => new AuditLogDto
            {
                Id = l.Id,
                Action = l.Action,
                EntityType = l.EntityType,
                EntityId = l.EntityId,
                TicketId = l.TicketId,
                Details = l.Details,
                PerformedByName = users.TryGetValue(l.PerformedByUserId, out var u) ? u.FullName : "Unknown",
                PerformedByRole = users.TryGetValue(l.PerformedByUserId, out var u2) ? u2.Role.Name : "Unknown",
                CreatedAt = l.CreatedAt
            }).ToList();
        }
    }
}