using ItHelpDesk.Domain.Entities.Authorization;

namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class ChatMessage
    {
        public int Id { get; set; }

        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public int SenderUserId { get; set; }
        public User? SenderUser { get; set; }

        public string MessageText { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }
}