using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class TeamService : ITeamService
    {
        private readonly AppDbContext _context;

        public TeamService(AppDbContext context)
        {
            _context = context;
        }

        // Small private helper so every method maps a Team the same way
        private static TeamDto ToDto(Team team)
        {
            return new TeamDto
            {
                Id = team.Id,
                Name = team.Name,
                Description = team.Description,
                Members = team.Members.Select(m => new TeamMemberDto
                {
                    UserId = m.UserId,
                    FullName = m.User?.FullName ?? $"User #{m.UserId}",
                    IsLeader = m.IsLeader
                }).ToList()
            };
        }

        public async Task<List<TeamDto>> GetAllTeamsAsync()
        {
            var teams = await _context.Teams
                .Include(t => t.Members)
                    .ThenInclude(m => m.User)
                .OrderBy(t => t.Name)
                .ToListAsync();

            return teams.Select(ToDto).ToList();
        }

        public async Task<TeamDto?> GetTeamByIdAsync(int teamId)
        {
            var team = await _context.Teams
                .Include(t => t.Members)
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(t => t.Id == teamId);

            return team == null ? null : ToDto(team);
        }

        public async Task<TeamDto> CreateTeamAsync(CreateTeamDto dto)
        {
            var team = new Team
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Teams.Add(team);
            await _context.SaveChangesAsync();

            // Reload with (empty) Members included 
            team.Members = new List<TeamMember>();
            return ToDto(team);
        }

        public async Task<bool> AddMemberAsync(int teamId, AddTeamMemberDto dto)
        {
            var teamExists = await _context.Teams.AnyAsync(t => t.Id == teamId);
            if (!teamExists) return false;

            var alreadyMember = await _context.TeamMembers
                .AnyAsync(tm => tm.TeamId == teamId && tm.UserId == dto.UserId);
            if (alreadyMember) return false; // no duplicates 

            // Only one Team Leader per team - if this new member is being added as
            // leader, demote whoever currently holds that title first
            if (dto.IsLeader)
            {
                var currentLeaders = await _context.TeamMembers
                    .Where(tm => tm.TeamId == teamId && tm.IsLeader)
                    .ToListAsync();
                foreach (var leader in currentLeaders)
                {
                    leader.IsLeader = false;
                }
            }

            _context.TeamMembers.Add(new TeamMember
            {
                TeamId = teamId,
                UserId = dto.UserId,
                IsLeader = dto.IsLeader,
                JoinedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveMemberAsync(int teamId, int userId)
        {
            var member = await _context.TeamMembers
                .FirstOrDefaultAsync(tm => tm.TeamId == teamId && tm.UserId == userId);
            if (member == null) return false;

            _context.TeamMembers.Remove(member);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetLeaderAsync(int teamId, int userId)
        {
            var members = await _context.TeamMembers
                .Where(tm => tm.TeamId == teamId)
                .ToListAsync();

            var target = members.FirstOrDefault(m => m.UserId == userId);
            if (target == null) return false; // person must already be a member of the team

            // Enforce exactly one leader: demote everyone else, promote the target
            foreach (var member in members)
            {
                member.IsLeader = member.UserId == userId;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteTeamAsync(int teamId)
        {
            var team = await _context.Teams.FindAsync(teamId);
            if (team == null) return false;

            // Any ticket still pointing at this team keeps its TeamId as a dangling
            // reference is avoided because the FK is Restrict
            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}