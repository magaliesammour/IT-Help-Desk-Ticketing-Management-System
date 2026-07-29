namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketStatus
    {
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public int StatusId { get; set; }
        public Status? Status { get; set; }

        public DateTime Date { get; set; } = DateTime.UtcNow;
    }
}