using ItHelpDesk.Domain.Entities.Authorization;

namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketWorkLog
    {
        public int Id { get; set; }

        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        // "Started", "Paused", "Finished", "HandedOff", "TeamCompleted"
        public string Action { get; set; } = string.Empty;

        // Required for Pause/Finish/TeamCompleted, null for Started
        public string? Reason { get; set; }

        // Only set when Action == "HandedOff" - who it was passed to
        public int? HandedOffToUserId { get; set; }
        public User? HandedOffToUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}