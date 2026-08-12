using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class TicketWorkService : ITicketWorkService
    {
        private readonly AppDbContext _context;
        private readonly INotificationService _notificationService;

        public TicketWorkService(AppDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        private async Task<bool> IsTeamMemberAsync(int teamId, int userId)
        {
            return await _context.TeamMembers.AnyAsync(tm => tm.TeamId == teamId && tm.UserId == userId);
        }

        private async Task<bool> IsTeamLeaderAsync(int teamId, int userId)
        {
            return await _context.TeamMembers.AnyAsync(tm => tm.TeamId == teamId && tm.UserId == userId && tm.IsLeader);
        }

        public async Task<List<TicketWorkLogDto>> GetWorkLogAsync(int ticketId)
        {
            var logs = await _context.TicketWorkLogs
                .Include(wl => wl.User)
                .Include(wl => wl.HandedOffToUser)
                .Where(wl => wl.TicketId == ticketId)
                .OrderBy(wl => wl.CreatedAt)
                .ToListAsync();

            return logs.Select(wl => new TicketWorkLogDto
            {
                Id = wl.Id,
                UserId = wl.UserId,
                UserName = wl.User?.FullName ?? $"User #{wl.UserId}",
                Action = wl.Action,
                Reason = wl.Reason,
                HandedOffToUserName = wl.HandedOffToUser?.FullName,
                CreatedAt = wl.CreatedAt
            }).ToList();
        }

        public async Task<string?> StartWorkAsync(int ticketId, int currentUserId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return "Ticket not found.";

            if (ticket.TeamId != null)
            {
                if (!await IsTeamMemberAsync(ticket.TeamId.Value, currentUserId))
                    return "You're not a member of this ticket's team.";
            }
            else
            {
                if (ticket.CurrentWorkerId != currentUserId)
                    return "This ticket isn't assigned to you.";
            }

            bool isFreeToStart = ticket.TeamWorkStatus == "NotStarted"
                || (ticket.CurrentWorkerId == currentUserId && ticket.TeamWorkStatus == "Paused");

            if (!isFreeToStart)
                return "This ticket is already being worked on by someone else.";

            ticket.CurrentWorkerId = currentUserId;
            ticket.TeamWorkStatus = "InProgress";

            _context.TicketWorkLogs.Add(new TicketWorkLog
            {
                TicketId = ticketId,
                UserId = currentUserId,
                Action = "Started",
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<string?> PauseWorkAsync(int ticketId, PauseWorkDto dto, int currentUserId)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason)) return "A reason is required to pause.";

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return "Ticket not found.";

            if (ticket.CurrentWorkerId != currentUserId || ticket.TeamWorkStatus != "InProgress")
                return "You don't currently have this ticket in progress.";

            ticket.TeamWorkStatus = "Paused";

            _context.TicketWorkLogs.Add(new TicketWorkLog
            {
                TicketId = ticketId,
                UserId = currentUserId,
                Action = "Paused",
                Reason = dto.Reason.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<string?> FinishAndHandOffAsync(int ticketId, FinishAndHandOffDto dto, int currentUserId)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason)) return "A reason is required to finish.";

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return "Ticket not found.";
            if (ticket.TeamId == null) return "This ticket isn't assigned to a team.";

            if (ticket.CurrentWorkerId != currentUserId || (ticket.TeamWorkStatus != "InProgress" && ticket.TeamWorkStatus != "Paused"))
                return "You don't currently have this ticket to finish.";

            if (dto.HandOffToUserId == currentUserId)
                return "You can't hand the ticket off to yourself.";

            if (!await IsTeamMemberAsync(ticket.TeamId.Value, dto.HandOffToUserId))
                return "That person isn't a member of this ticket's team.";

            ticket.CurrentWorkerId = dto.HandOffToUserId;
            ticket.TeamWorkStatus = "NotStarted";

            _context.TicketWorkLogs.Add(new TicketWorkLog
            {
                TicketId = ticketId,
                UserId = currentUserId,
                Action = "HandedOff",
                Reason = dto.Reason.Trim(),
                HandedOffToUserId = dto.HandOffToUserId,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            await _notificationService.NotifyTicketEventAsync(
                ticketId, ticket.UserId, dto.HandOffToUserId, "HandedOff",
                $"Ticket #{ticketId} was handed off to you", currentUserId
            );

            return null;
        }

        public async Task<string?> FinishWorkSingleAsync(int ticketId, string reason, int currentUserId)
        {
            if (string.IsNullOrWhiteSpace(reason)) return "A reason is required to finish.";

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return "Ticket not found.";

            if (ticket.CurrentWorkerId != currentUserId || (ticket.TeamWorkStatus != "InProgress" && ticket.TeamWorkStatus != "Paused"))
                return "You don't currently have this ticket to finish.";

            ticket.TeamWorkStatus = "TeamCompleted";

            _context.TicketWorkLogs.Add(new TicketWorkLog
            {
                TicketId = ticketId,
                UserId = currentUserId,
                Action = "Finished",
                Reason = reason.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<string?> TeamCompleteAsync(int ticketId, TeamCompleteDto dto, int currentUserId)
        {
            if (string.IsNullOrWhiteSpace(dto.Reason)) return "A reason is required to mark the team's work complete.";

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return "Ticket not found.";
            if (ticket.TeamId == null) return "This ticket isn't assigned to a team.";

            if (!await IsTeamLeaderAsync(ticket.TeamId.Value, currentUserId))
                return "Only the Team Leader can mark the whole team's work as complete.";

            ticket.TeamWorkStatus = "TeamCompleted";

            _context.TicketWorkLogs.Add(new TicketWorkLog
            {
                TicketId = ticketId,
                UserId = currentUserId,
                Action = "TeamCompleted",
                Reason = dto.Reason.Trim(),
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<string?> AssignToTeamAsync(int ticketId, int teamId, int currentUserId, int currentRoleId)
        {
            if (currentRoleId != 3 && currentRoleId != 4)
                return "Only a Manager or Admin can assign a ticket to a team.";

            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return "Ticket not found.";

            var teamExists = await _context.Teams.AnyAsync(t => t.Id == teamId);
            if (!teamExists) return "Team not found.";

            ticket.TeamId = teamId;
            ticket.CurrentWorkerId = null;
            ticket.TeamWorkStatus = "NotStarted";

            
            _context.TicketUsers.Add(new TicketUser
            {
                TicketId = ticketId,
                UserId = 0,
                Date = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            var teamMembers = await _context.TeamMembers.Where(tm => tm.TeamId == teamId).ToListAsync();
            foreach (var member in teamMembers)
            {
                await _notificationService.NotifyTicketEventAsync(
                    ticketId, currentUserId, member.UserId, "Assigned",
                    $"Ticket #{ticketId} was assigned to your team", currentUserId
                );
            }
            await _notificationService.NotifyTicketEventAsync(
                ticketId, ticket.UserId, null, "Assigned",
                $"Ticket #{ticketId} was assigned to a team", currentUserId
            );

            return null;
        }

        public async Task<TeamAnalyticsDto?> GetTeamAnalyticsAsync(int teamId)
        {
            var team = await _context.Teams
                .Include(t => t.Members)
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(t => t.Id == teamId);

            if (team == null) return null;

            var tickets = await _context.Tickets
                .Include(t => t.CurrentWorker)
                .Where(t => t.TeamId == teamId)
                .ToListAsync();

            var ticketIds = tickets.Select(t => t.Id).ToList();

            var allStatusRows = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();
            var latestStatusLookup = allStatusRows
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allWorkLogs = await _context.TicketWorkLogs
                .Include(wl => wl.User)
                .Include(wl => wl.HandedOffToUser)
                .Where(wl => ticketIds.Contains(wl.TicketId))
                .OrderBy(wl => wl.CreatedAt)
                .ToListAsync();

            var ticketSummaries = new List<TeamTicketSummaryDto>();
            int activeCount = 0, completedCount = 0;

            foreach (var ticket in tickets)
            {
                latestStatusLookup.TryGetValue(ticket.Id, out var status);
                var ticketLogs = allWorkLogs.Where(wl => wl.TicketId == ticket.Id).ToList();

                if (ticket.TeamWorkStatus == "TeamCompleted") completedCount++;
                else activeCount++;

                ticketSummaries.Add(new TeamTicketSummaryDto
                {
                    TicketId = ticket.Id,
                    TicketDescription = ticket.TicketDescription,
                    CurrentStatusDescription = status?.Status?.StatusDescription ?? "Unknown",
                    TeamWorkStatus = ticket.TeamWorkStatus,
                    CurrentWorkerName = ticket.CurrentWorker?.FullName,
                    WorkLog = ticketLogs.Select(wl => new TicketWorkLogDto
                    {
                        Id = wl.Id,
                        UserId = wl.UserId,
                        UserName = wl.User?.FullName ?? $"User #{wl.UserId}",
                        Action = wl.Action,
                        Reason = wl.Reason,
                        HandedOffToUserName = wl.HandedOffToUser?.FullName,
                        CreatedAt = wl.CreatedAt
                    }).ToList()
                });
            }

            var memberStats = team.Members.Select(m =>
            {
                var myLogs = allWorkLogs.Where(wl => wl.UserId == m.UserId).ToList();
                var isCurrentlyWorking = tickets.Any(t => t.CurrentWorkerId == m.UserId && t.TeamWorkStatus == "InProgress");

                return new TeamMemberStatsDto
                {
                    UserId = m.UserId,
                    FullName = m.User?.FullName ?? $"User #{m.UserId}",
                    IsLeader = m.IsLeader,
                    IsCurrentlyWorking = isCurrentlyWorking,
                    TimesStarted = myLogs.Count(l => l.Action == "Started"),
                    TimesPaused = myLogs.Count(l => l.Action == "Paused"),
                    TimesFinishedOrHandedOff = myLogs.Count(l => l.Action == "HandedOff" || l.Action == "Finished" || l.Action == "TeamCompleted")
                };
            }).ToList();

            return new TeamAnalyticsDto
            {
                TeamId = team.Id,
                TeamName = team.Name,
                TotalTickets = tickets.Count,
                ActiveTickets = activeCount,
                CompletedTickets = completedCount,
                MemberStats = memberStats,
                Tickets = ticketSummaries.OrderByDescending(t => t.TicketId).ToList()
            };
        }

        public async Task<List<AgentActivityDto>> GetAllAgentActivityAsync()
        {
            var agents = await _context.Users.Where(u => u.RoleId == 2).ToListAsync();

            var activeTickets = await _context.Tickets
                .Where(t => t.CurrentWorkerId != null && (t.TeamWorkStatus == "InProgress" || t.TeamWorkStatus == "Paused"))
                .ToListAsync();

            var allLogs = await _context.TicketWorkLogs
                .Include(wl => wl.User)
                .Include(wl => wl.Ticket)
                .OrderByDescending(wl => wl.CreatedAt)
                .Take(500)
                .ToListAsync();

            var allTicketsList = await _context.Tickets.ToListAsync();
            var latestStatuses = await _context.TicketStatuses.Include(ts => ts.Status).ToListAsync();
            var latestStatusByTicket = latestStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().Status?.StatusDescription ?? "");

            var result = new List<AgentActivityDto>();

            foreach (var agent in agents)
            {
                var currentTicket = activeTickets.FirstOrDefault(t => t.CurrentWorkerId == agent.Id);
                var myLogs = allLogs.Where(l => l.UserId == agent.Id).Take(30).ToList();

                var totalAssigned = allTicketsList.Count(t =>
                    t.CurrentWorkerId == agent.Id &&
                    latestStatusByTicket.GetValueOrDefault(t.Id) != "Closed"
                );

                result.Add(new AgentActivityDto
                {
                    UserId = agent.Id,
                    FullName = agent.FullName,
                    CurrentStatus = currentTicket == null ? "Idle" : currentTicket.TeamWorkStatus == "InProgress" ? "Working" : "Paused",
                    CurrentTicketId = currentTicket?.Id,
                    CurrentTicketDescription = currentTicket?.TicketDescription,
                    TotalAssignedTickets = totalAssigned,
                    LastActionAt = myLogs.FirstOrDefault()?.CreatedAt,
                    RecentActions = myLogs.Select(l => new TicketWorkLogDto
                    {
                        Id = l.Id,
                        UserId = l.UserId,
                        UserName = l.User?.FullName ?? $"User #{l.UserId}",
                        Action = l.Action,
                        Reason = l.Reason,
                        CreatedAt = l.CreatedAt,
                        TicketId = l.TicketId,
                        TicketDescription = l.Ticket?.TicketDescription
                    }).ToList()
                });
            }

            return result.OrderByDescending(a => a.CurrentStatus == "Working").ThenByDescending(a => a.LastActionAt).ToList();
        }
    }
}