using ItHelpDesk.Domain.Entities.Authorization;

namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TicketAttachment
    {
        public int Id { get; set; }

        // every attachment belongs to a ticket
        public int TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        // Nullable - null means attached directly to the ticket,
        // set means attached to a specific comment (inherits that comment's IsInternal visibility)
        public int? TicketCommentId { get; set; }
        public TicketComment? TicketComment { get; set; }

        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public string StoragePath { get; set; } = string.Empty;

        public int UploadedByUserId { get; set; }
        public User? UploadedByUser { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}