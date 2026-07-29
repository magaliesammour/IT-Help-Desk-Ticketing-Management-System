namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketUser
    {
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public int UserId { get; set; }

        public DateTime Date { get; set; } = DateTime.UtcNow;
    }
}