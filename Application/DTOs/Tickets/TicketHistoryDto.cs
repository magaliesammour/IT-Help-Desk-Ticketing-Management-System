namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class TicketHistoryDto
    {
        public int TicketId { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CurrentStatusDescription { get; set; } = "";
        public string TotalWorkTimeFormatted { get; set; } = "";
        public List<AgentWorkTimeDto> AgentWorkTimes { get; set; } = new();
        public List<TicketHistoryEventDto> Timeline { get; set; } = new();
    }

    public class AgentWorkTimeDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = "";
        public string RoleName { get; set; } = "";
        public string WorkTimeFormatted { get; set; } = "";
    }

    public class TicketHistoryEventDto
    {
        public string EventType { get; set; } = ""; 
        public string FromValue { get; set; } = "";
        public string ToValue { get; set; } = "";
        public string? ChangedByName { get; set; }
        public DateTime Date { get; set; }
    }
}