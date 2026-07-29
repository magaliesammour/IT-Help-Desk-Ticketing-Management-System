namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketAttachment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        public DateTime TicketAttachmentDate { get; set; } = DateTime.UtcNow;

        public ICollection<TicketAttachmentFile> Files { get; set; } = new List<TicketAttachmentFile>();
    }
}