namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class TicketDetailDto
    {
        public int Id { get; set; }
        public string TicketDescription { get; set; } = string.Empty;
        public DateTime TicketDate { get; set; }

        public int CategoryId { get; set; }
        public string CategoryDescription { get; set; } = string.Empty;

        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;

        public string CurrentStatusDescription { get; set; } = string.Empty;
        public string CurrentPriorityDescription { get; set; } = string.Empty;
        public int? AssignedUserId { get; set; }
        public List<StatusHistoryItemDto> StatusHistory { get; set; } = new();
        public List<CommentDto> Comments { get; set; } = new();
        public bool IsEditable { get; set; }
        public DateTime SlaDeadline { get; set; }
        public string SlaStatus { get; set; } = "Safe";
        public int? TeamId { get; set; }
        public string? TeamName { get; set; }
        public int? CurrentWorkerId { get; set; }
        public string? CurrentWorkerName { get; set; }
        public string TeamWorkStatus { get; set; } = "NotStarted";

    }

    public class StatusHistoryItemDto
    {
        public string StatusDescription { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }

    public class CommentDto
    {
        public int Id { get; set; }
        public string TicketCommentText { get; set; } = string.Empty;
        public DateTime TicketCommentDate { get; set; }
        public string CommenterName { get; set; } = string.Empty;
        public bool IsInternal { get; set; }
        public int? ParentCommentId { get; set; }
    }
}