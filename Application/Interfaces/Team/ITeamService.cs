using ItHelpDesk.Application.DTOs.Tickets;

namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface ITeamService
    {
        // Anyone logged in can see the list of teams 
        Task<List<TeamDto>> GetAllTeamsAsync();

        Task<TeamDto?> GetTeamByIdAsync(int teamId);

        // Admin/Manager only 
        Task<TeamDto> CreateTeamAsync(CreateTeamDto dto);
        Task<bool> AddMemberAsync(int teamId, AddTeamMemberDto dto);
        Task<bool> RemoveMemberAsync(int teamId, int userId);
        Task<bool> SetLeaderAsync(int teamId, int userId);
        Task<bool> DeleteTeamAsync(int teamId);
    }
}