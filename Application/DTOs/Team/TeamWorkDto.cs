using ItHelpDesk.Application.DTOs.Tickets;

public class TeamTicketSummaryDto
{
    public int TicketId { get; set; }
    public string TicketDescription { get; set; } = string.Empty;
    public string CurrentStatusDescription { get; set; } = string.Empty;
    public string TeamWorkStatus { get; set; } = string.Empty;
    public string? CurrentWorkerName { get; set; }
    public List<TicketWorkLogDto> WorkLog { get; set; } = new();
}

public class TeamMemberStatsDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool IsLeader { get; set; }
    public bool IsCurrentlyWorking { get; set; } // true if they're CurrentWorker on any active ticket right now
    public int TimesStarted { get; set; }
    public int TimesPaused { get; set; }
    public int TimesFinishedOrHandedOff { get; set; }
}

public class TeamAnalyticsDto
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public int TotalTickets { get; set; }
    public int ActiveTickets { get; set; }
    public int CompletedTickets { get; set; }
    public List<TeamMemberStatsDto> MemberStats { get; set; } = new();
    public List<TeamTicketSummaryDto> Tickets { get; set; } = new();
}
public class AgentActivityDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string CurrentStatus { get; set; } = "Idle"; // Working, Paused, Idle
    public int? CurrentTicketId { get; set; }
    public string? CurrentTicketDescription { get; set; }
    public DateTime? LastActionAt { get; set; }
    public List<TicketWorkLogDto> RecentActions { get; set; } = new();
    public int TotalAssignedTickets { get; set; }
}

public class TicketWorkLogDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? HandedOffToUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? TicketId { get; set; }
    public string? TicketDescription { get; set; }
}