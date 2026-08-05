namespace ItHelpDesk.Application.DTOs
{
    public class AuditLogDto
    {
        public int Id { get; set; }
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int? EntityId { get; set; }
        public int? TicketId { get; set; }
        public string Details { get; set; } = string.Empty;
        public string PerformedByName { get; set; } = string.Empty;
        public string PerformedByRole { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}