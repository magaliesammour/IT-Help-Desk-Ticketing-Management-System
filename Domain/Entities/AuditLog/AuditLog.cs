namespace ItHelpDesk.Domain.Entities
{
    public class AuditLog
    {
        public int Id { get; set; }
        public string Action { get; set; } = string.Empty;       
        public string EntityType { get; set; } = string.Empty;   
        public int? EntityId { get; set; }                      
        public int? TicketId { get; set; }                
        public string Details { get; set; } = string.Empty;    
        public int PerformedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}