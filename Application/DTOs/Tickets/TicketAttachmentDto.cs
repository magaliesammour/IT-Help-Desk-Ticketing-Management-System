namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class TicketAttachmentDto
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public int? TicketCommentId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public string FileUrl { get; set; } = string.Empty;
        public int UploadedByUserId { get; set; }
        public string? UploadedByUserName { get; set; }
        public DateTime UploadedAt { get; set; }
        public bool IsInternal { get; set; }
    }

    public class UploadTicketAttachmentRequest
    {
        // TicketId and TicketCommentId come from the route, not the body -
        // this DTO just carries the file itself via IFormFile in the controller action.
    }
}