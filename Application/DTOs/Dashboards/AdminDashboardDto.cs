namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class AdminDashboardDto
    {
        public int TotalTickets { get; set; }
        public int UnassignedCount { get; set; }
        public int OpenCount { get; set; }
        public int InProgressCount { get; set; }
        public int EscalatedCount { get; set; } // Critical priority tickets still Open/In Progress
        public string AvgResolutionFormatted { get; set; } = "N/A";

        public int CriticalCount { get; set; }
        public int HighCount { get; set; }
        public int MediumCount { get; set; }
        public int LowCount { get; set; }
        public int ResolvedCount { get; set; }

        public List<TicketListItemDto> RecentlyUpdated { get; set; } = new();
        public List<AgentWorkloadDto> AgentWorkload { get; set; } = new();
    }
}