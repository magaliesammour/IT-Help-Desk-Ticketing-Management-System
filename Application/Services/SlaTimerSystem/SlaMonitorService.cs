using ItHelpDesk.Application.Helpers;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services.Tickets
{
    // Runs continuously in the background, checking every 2 minutes for tickets
    // that just breached their SLA deadline while still Open/In Progress, and
    // fires a notification (in-app + email) the first time each one breaches.
    public class SlaMonitorService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(2);

        public SlaMonitorService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckForBreachesAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[SlaMonitorService] Error during SLA check: {ex.Message}");
                }

                await Task.Delay(CheckInterval, stoppingToken);
            }
        }

        private async Task CheckForBreachesAsync()
        {
            // BackgroundService is a singleton, but AppDbContext/INotificationService
            // are scoped, so I need my own scope for each check cycle
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

            var now = DateTime.UtcNow;

            var allTickets = await context.Tickets.ToListAsync();
            var ticketIds = allTickets.Select(t => t.Id).ToList();

            var latestStatuses = await context.TicketStatuses
                .Where(ts => ticketIds.Contains(ts.TicketId))
                .Include(ts => ts.Status)
                .ToListAsync();
            var statusLookup = latestStatuses
                .GroupBy(ts => ts.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var latestPriorities = await context.TicketPriorities
                .Where(tp => ticketIds.Contains(tp.TicketId))
                .Include(tp => tp.Priority)
                .ToListAsync();
            var priorityLookup = latestPriorities
                .GroupBy(tp => tp.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First());

            var allAssignments = await context.TicketUsers
                .Where(tu => ticketIds.Contains(tu.TicketId))
                .ToListAsync();
            var latestAssignment = allAssignments
                .GroupBy(tu => tu.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Date).First().UserId);

            foreach (var ticket in allTickets)
            {
                // Already notified for this breach: skip
                if (ticket.SlaBreachNotifiedAt != null) continue;

                statusLookup.TryGetValue(ticket.Id, out var status);
                var statusDesc = status?.Status?.StatusDescription ?? "Unknown";

                // Only Open/In Progress tickets can breach - Resolved/Closed are done
                if (statusDesc != "Open" && statusDesc != "In Progress") continue;

                priorityLookup.TryGetValue(ticket.Id, out var priority);
                var priorityDesc = priority?.Priority?.PriorityDescription ?? "Medium";

                var slaStatus = SlaHelper.GetStatus(ticket.TicketDate, priorityDesc, statusDesc, now);
                if (slaStatus != "Breached") continue;

                latestAssignment.TryGetValue(ticket.Id, out var assignedUserId);
                int? assignedAgentId = assignedUserId == 0 ? null : assignedUserId;

                // triggeredByUserId: 0 means "no human actor" - since 0 never matches
                // a real user, both creator and assigned agent still get notified
                await notificationService.NotifyTicketEventAsync(
                    ticket.Id,
                    ticket.UserId,
                    assignedAgentId,
                    "SlaBreached",
                    $"Ticket #{ticket.Id} has breached its SLA deadline",
                    0
                );

                ticket.SlaBreachNotifiedAt = now;
            }

            await context.SaveChangesAsync();
        }
    }
}