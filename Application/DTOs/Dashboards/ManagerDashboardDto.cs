namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class ManagerDashboardDto
    {
        public int TotalTickets { get; set; }
        public int OpenCount { get; set; }
        public int InProgressCount { get; set; }
        public int ResolvedCount { get; set; }
        public int ClosedCount { get; set; }
        public List<AgentWorkloadDto> AgentWorkload { get; set; } = new();
    }
}