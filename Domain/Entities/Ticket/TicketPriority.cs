namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketPriority
    {
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public int PriorityId { get; set; }
        public Priority? Priority { get; set; }

        public DateTime Date { get; set; } = DateTime.UtcNow;
    }
}