namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class NameCountDto
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class DayTrendDto
    {
        public string Day { get; set; } = string.Empty;
        public int Created { get; set; }
        public int Closed { get; set; }
    }

    public class SlaPriorityComplianceDto
    {
        public string Priority { get; set; } = string.Empty;
        public int TotalResolved { get; set; }
        public int MetSla { get; set; }
        public double CompliancePercent { get; set; }
    }

    public class AgentPerformanceDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int TicketsResolved { get; set; }
        public string AvgResolutionFormatted { get; set; } = "N/A";
        public double SlaCompliancePercent { get; set; }
    }

    public class AtRiskTicketDto
    {
        public int TicketId { get; set; }
        public string TicketDescription { get; set; } = string.Empty;
        public string? AssignedAgentName { get; set; }
        public string SlaStatus { get; set; } = string.Empty;
        public DateTime SlaDeadline { get; set; }
    }

    public class ReportsDataDto
    {
        public List<NameCountDto> TicketsByCategory { get; set; } = new();
        public List<NameCountDto> PriorityBreakdown { get; set; } = new();
        public List<DayTrendDto> TicketsOverTime { get; set; } = new();
        public List<MonthTrendDto> TicketsByMonth { get; set; } = new();
        public List<NameCountDto> UsersByRole { get; set; } = new();
        public List<EmployeeActivityDto> EmployeeActivity { get; set; } = new();

        // SLA Reports
        public double OverallSlaCompliancePercent { get; set; }
        public int CurrentlyBreachedCount { get; set; }
        public List<SlaPriorityComplianceDto> SlaByPriority { get; set; } = new();
        public List<AgentPerformanceDto> AgentPerformance { get; set; } = new();
        public List<AtRiskTicketDto> AtRiskTickets { get; set; } = new();
    }
    public class MonthTrendDto
    {
        public string Month { get; set; } = string.Empty;
        public int Created { get; set; }
        public int Closed { get; set; }
    }
    public class EmployeeActivityDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int TicketsCreated { get; set; }
        public int CommentsPosted { get; set; }
        public DateTime? LastActivityDate { get; set; }
    }
}