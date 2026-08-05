namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class ItAgentDashboardDto
    {
        public int TotalAssigned { get; set; }
        public int OpenCount { get; set; }
        public int InProgressCount { get; set; }
        public int ClosedCount { get; set; }
        public List<TicketListItemDto> AssignedTickets { get; set; } = new();
        public List<TicketListItemDto> RecentlyClosed { get; set; } = new();
    }
}