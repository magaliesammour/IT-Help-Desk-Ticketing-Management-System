namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketAttachmentFile
    {
        public int TicketAttachmentId { get; set; }
        public TicketAttachment? TicketAttachment { get; set; }

        public int FileId { get; set; }
        public FileEntity? File { get; set; }

        public DateTime TicketAttachmentDate { get; set; } = DateTime.UtcNow;
    }
}