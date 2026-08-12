namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class TeamMemberDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public bool IsLeader { get; set; }
    }

    public class TeamDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<TeamMemberDto> Members { get; set; } = new();
    }

    public class CreateTeamDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class AddTeamMemberDto
    {
        public int UserId { get; set; }
        public bool IsLeader { get; set; } = false;
    }

    public class AssignTeamRequestDto
    {
        public int TeamId { get; set; }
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
    }

    public class StartWorkDto
    {
       
    }

    public class PauseWorkDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    public class FinishAndHandOffDto
    {
        public string Reason { get; set; } = string.Empty;
        public int HandOffToUserId { get; set; }
    }

    public class TeamCompleteDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    
    public class FinishSoloDto
    {
        public string Reason { get; set; } = string.Empty;
    }

    //Team analytics 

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
        public bool IsCurrentlyWorking { get; set; }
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
}