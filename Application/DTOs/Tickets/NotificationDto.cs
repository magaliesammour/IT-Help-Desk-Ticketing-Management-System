namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? TriggeredByUserName { get; set; }
    }
}