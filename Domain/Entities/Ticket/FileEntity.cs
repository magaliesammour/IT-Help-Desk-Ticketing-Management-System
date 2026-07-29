namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class FileEntity
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public long TicketAttachmentFileSize { get; set; }
        public string StoragePath { get; set; } = string.Empty;
    }
}