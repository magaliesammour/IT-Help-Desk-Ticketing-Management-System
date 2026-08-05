using ItHelpDesk.Application.DTOs;

namespace ItHelpDesk.Application.Interfaces
{
    public interface IAuditLogService
    {
        Task LogAsync(string action, string entityType, int? entityId, int? ticketId, string details, int performedByUserId);
        Task<List<AuditLogDto>> GetAllLogsAsync(int? ticketId = null);

    }
}