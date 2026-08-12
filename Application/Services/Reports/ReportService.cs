using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Helpers;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class ReportService : IReportService
    {
        private readonly AppDbContext _context;

        private const int Employee = 1;
        private const int ItAgent = 2;
        private const int Manager = 3;
        private const int Admin = 4;

        public ReportService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<ReportsDataDto> GetReportsDataAsync()
        {
            var now = DateTime.UtcNow;

            var allTickets = await _context.Tickets.Include(t => t.Category).ToListAsync();
            var ticketIds = allTickets.Select(t => t.Id).ToList();

            var allStatusRows = await _context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();
            var latestStatusLookup = allStatusRows
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allPriorityRows = await _context.TicketPriorities
                .Where(tp => ticketIds.Contains(tp.TicketId))
                .Include(tp => tp.Priority)
                .ToListAsync();
            var latestPriorityLookup = allPriorityRows
                .GroupBy(tp => tp.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allAssignmentRows = await _context.TicketUsers
                .Where(tu => ticketIds.Contains(tu.TicketId))
                .ToListAsync();
            var latestAssignmentLookup = allAssignmentRows
                .GroupBy(tu => tu.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().UserId);

            // Tickets by category 
            var ticketsByCategory = allTickets
                .GroupBy(t => t.Category?.CategoryDescription ?? "Uncategorized")
                .Select(g => new NameCountDto { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            //Priority breakdown 
            var priorityBreakdown = allTickets
                .Select(t =>
                {
                    latestPriorityLookup.TryGetValue(t.Id, out var p);
                    return p?.Priority?.PriorityDescription ?? "Unknown";
                })
                .GroupBy(name => name)
                .Select(g => new NameCountDto { Name = g.Key, Count = g.Count() })
                .ToList();

            //Tickets created vs closed
            var closedStatusRows = allStatusRows.Where(ts => ts.Status?.StatusDescription == "Closed").ToList();
            var ticketsOverTime = new List<DayTrendDto>();
            for (int i = 6; i >= 0; i--)
            {
                var day = now.Date.AddDays(-i);
                var createdCount = allTickets.Count(t => t.TicketDate.Date == day);
                var closedCount = closedStatusRows.Count(ts => ts.Date.Date == day);
                ticketsOverTime.Add(new DayTrendDto
                {
                    Day = day.ToString("ddd"),
                    Created = createdCount,
                    Closed = closedCount
                });
            }

            //Tickets by month
            var ticketsByMonth = new List<MonthTrendDto>();
            for (int i = 5; i >= 0; i--)
            {
                var monthStart = new DateTime(now.Year, now.Month, 1).AddMonths(-i);
                var monthEnd = monthStart.AddMonths(1);

                var createdCount = allTickets.Count(t => t.TicketDate >= monthStart && t.TicketDate < monthEnd);
                var closedCount = closedStatusRows.Count(ts => ts.Date >= monthStart && ts.Date < monthEnd);

                ticketsByMonth.Add(new MonthTrendDto
                {
                    Month = monthStart.ToString("MMM yyyy"),
                    Created = createdCount,
                    Closed = closedCount
                });
            }

            //  Users by role 
            var allUsers = await _context.Users.ToListAsync();
            var roleNames = new Dictionary<int, string> { [Employee] = "Employee", [ItAgent] = "IT Agent", [Manager] = "Manager", [Admin] = "Admin" };
            var usersByRole = allUsers
                .GroupBy(u => u.RoleId)
                .Select(g => new NameCountDto { Name = roleNames.TryGetValue(g.Key, out var n) ? n : "Unknown", Count = g.Count() })
                .ToList();

            // SLA compliance (overall + by priority), based on resolved/closed tickets 
            var resolvedTickets = new List<(Domain.Entities.Tickets.Ticket Ticket, DateTime ResolvedDate, string PriorityDesc, bool Met)>();

            foreach (var ticket in allTickets)
            {
                latestStatusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "";
                if (statusDesc != "Resolved" && statusDesc != "Closed") continue;

                latestPriorityLookup.TryGetValue(ticket.Id, out var priority);
                var priorityDesc = priority?.Priority?.PriorityDescription ?? "Medium";

                var deadline = SlaHelper.GetDeadline(ticket.TicketDate, priorityDesc);
                var met = status!.Date <= deadline;

                resolvedTickets.Add((ticket, status.Date, priorityDesc, met));
            }

            double overallCompliance = resolvedTickets.Count > 0
                ? Math.Round(resolvedTickets.Count(r => r.Met) * 100.0 / resolvedTickets.Count, 1)
                : 0;

            var slaByPriority = resolvedTickets
                .GroupBy(r => r.PriorityDesc)
                .Select(g => new SlaPriorityComplianceDto
                {
                    Priority = g.Key,
                    TotalResolved = g.Count(),
                    MetSla = g.Count(r => r.Met),
                    CompliancePercent = Math.Round(g.Count(r => r.Met) * 100.0 / g.Count(), 1)
                })
                .ToList();

            // Currently breached / at-risk 
            var userLookup = allUsers.ToDictionary(u => u.Id, u => u.FullName);
            int currentlyBreached = 0;
            var atRiskTickets = new List<AtRiskTicketDto>();

            foreach (var ticket in allTickets)
            {
                latestStatusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "";
                if (statusDesc != "Open" && statusDesc != "In Progress") continue;

                latestPriorityLookup.TryGetValue(ticket.Id, out var priority);
                var priorityDesc = priority?.Priority?.PriorityDescription ?? "Medium";

                var liveSlaStatus = SlaHelper.GetStatus(ticket.TicketDate, priorityDesc, statusDesc, now);
                if (liveSlaStatus == "Breached") currentlyBreached++;

                if (liveSlaStatus == "Warning" || liveSlaStatus == "Breached")
                {
                    latestAssignmentLookup.TryGetValue(ticket.Id, out var assignedUserId);
                    string? agentName = assignedUserId != 0 && userLookup.TryGetValue(assignedUserId, out var name) ? name : null;

                    atRiskTickets.Add(new AtRiskTicketDto
                    {
                        TicketId = ticket.Id,
                        TicketDescription = ticket.TicketDescription,
                        AssignedAgentName = agentName,
                        SlaStatus = liveSlaStatus,
                        SlaDeadline = SlaHelper.GetDeadline(ticket.TicketDate, priorityDesc)
                    });
                }
            }

            //  Agent performance 
            var itAgents = allUsers.Where(u => u.RoleId == ItAgent).ToList();
            var agentPerformance = new List<AgentPerformanceDto>();

            foreach (var agent in itAgents)
            {
                var agentResolvedTickets = resolvedTickets
                    .Where(r => latestAssignmentLookup.TryGetValue(r.Ticket.Id, out var assignedId) && assignedId == agent.Id)
                    .ToList();

                if (agentResolvedTickets.Count == 0)
                {
                    agentPerformance.Add(new AgentPerformanceDto
                    {
                        UserId = agent.Id,
                        FullName = agent.FullName,
                        TicketsResolved = 0,
                        AvgResolutionFormatted = "N/A",
                        SlaCompliancePercent = 0
                    });
                    continue;
                }

                var avgTicks = (long)agentResolvedTickets.Average(r => (r.ResolvedDate - r.Ticket.TicketDate).Ticks);
                var avgSpan = TimeSpan.FromTicks(avgTicks);

                agentPerformance.Add(new AgentPerformanceDto
                {
                    UserId = agent.Id,
                    FullName = agent.FullName,
                    TicketsResolved = agentResolvedTickets.Count,
                    AvgResolutionFormatted = avgSpan.TotalDays >= 1 ? $"{avgSpan.TotalDays:0.0}d" : $"{(int)avgSpan.TotalHours}h {avgSpan.Minutes}m",
                    SlaCompliancePercent = Math.Round(agentResolvedTickets.Count(r => r.Met) * 100.0 / agentResolvedTickets.Count, 1)
                });
            }

            //  Employee activity 
            var allComments = await _context.TicketComments.ToListAsync();
            var employees = allUsers.Where(u => u.RoleId == Employee).ToList();
            var employeeActivity = new List<EmployeeActivityDto>();

            foreach (var emp in employees)
            {
                var empTickets = allTickets.Where(t => t.UserId == emp.Id).ToList();
                var empComments = allComments.Where(c => c.UserId == emp.Id).ToList();

                DateTime? lastActivity = null;
                if (empTickets.Any()) lastActivity = empTickets.Max(t => t.TicketDate);
                if (empComments.Any())
                {
                    var lastCommentDate = empComments.Max(c => c.TicketCommentDate);
                    if (lastActivity == null || lastCommentDate > lastActivity) lastActivity = lastCommentDate;
                }

                employeeActivity.Add(new EmployeeActivityDto
                {
                    UserId = emp.Id,
                    FullName = emp.FullName,
                    TicketsCreated = empTickets.Count,
                    CommentsPosted = empComments.Count,
                    LastActivityDate = lastActivity
                });
            }

            return new ReportsDataDto
            {
                TicketsByCategory = ticketsByCategory,
                PriorityBreakdown = priorityBreakdown,
                TicketsOverTime = ticketsOverTime,
                TicketsByMonth = ticketsByMonth,
                UsersByRole = usersByRole,
                OverallSlaCompliancePercent = overallCompliance,
                CurrentlyBreachedCount = currentlyBreached,
                SlaByPriority = slaByPriority,
                AgentPerformance = agentPerformance.OrderByDescending(a => a.TicketsResolved).ToList(),
                AtRiskTickets = atRiskTickets.OrderBy(a => a.SlaDeadline).ToList(),
                EmployeeActivity = employeeActivity.OrderByDescending(e => e.TicketsCreated).ToList()
            };
        }
    }
}