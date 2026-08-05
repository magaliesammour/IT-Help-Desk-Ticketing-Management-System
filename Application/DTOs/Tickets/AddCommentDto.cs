namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class AddCommentDto
    {
        public string TicketCommentText { get; set; } = string.Empty;
        public bool IsInternal { get; set; }
        public int? ParentCommentId { get; set; }
    }
}