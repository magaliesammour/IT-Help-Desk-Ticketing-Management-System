using ItHelpDesk.Domain.Entities.Authorization;

namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class Notification
    {
        public int Id { get; set; }

        // Who this notification is for
        public int UserId { get; set; }
        public User? User { get; set; }

        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        // Who triggered the event this notification is about (not who receives it)
        public int TriggeredByUserId { get; set; }
        public User? TriggeredByUser { get; set; }

        // e.g. "StatusChanged", "PriorityChanged", "Assigned", "CommentAdded"
        public string EventType { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}