using ItHelpDesk.Application.DTOs.Tickets;

namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface ITicketWorkService
    {
        Task<List<TicketWorkLogDto>> GetWorkLogAsync(int ticketId);

        Task<string?> StartWorkAsync(int ticketId, int currentUserId);
        Task<string?> PauseWorkAsync(int ticketId, PauseWorkDto dto, int currentUserId);
        Task<string?> FinishAndHandOffAsync(int ticketId, FinishAndHandOffDto dto, int currentUserId);
        Task<string?> TeamCompleteAsync(int ticketId, TeamCompleteDto dto, int currentUserId);
        Task<string?> FinishWorkSingleAsync(int ticketId, string reason, int currentUserId); Task<string?> AssignToTeamAsync(int ticketId, int teamId, int currentUserId, int currentRoleId);
        Task<TeamAnalyticsDto?> GetTeamAnalyticsAsync(int teamId);
        Task<List<AgentActivityDto>> GetAllAgentActivityAsync();
    }
}