namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketComment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }
        public string TicketCommentText { get; set; } = string.Empty;
        public DateTime TicketCommentDate { get; set; } = DateTime.UtcNow;
        public int UserId { get; set; }
        public bool IsInternal { get; set; }
        public int? ParentCommentId { get; set; }

        public ICollection<TicketAttachment> Attachments { get; set; } = new List<TicketAttachment>();
    }
}