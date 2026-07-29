namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketComment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public string TicketCommentText { get; set; } = string.Empty;
        public DateTime TicketCommentDate { get; set; } = DateTime.UtcNow;
    }
}