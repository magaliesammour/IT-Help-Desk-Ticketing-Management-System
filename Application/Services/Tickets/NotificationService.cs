using ItHelpDesk.Application.Interfaces.Email;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using ItHelpDesk.Presentation.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IEmailService _emailService;

        public NotificationService(AppDbContext context, IHubContext<NotificationHub> hubContext, IEmailService emailService)
        {
            _context = context;
            _hubContext = hubContext;
            _emailService = emailService;
        }

        public async Task NotifyTicketEventAsync(
            int ticketId,
            int ticketCreatorUserId,
            int? assignedAgentUserId,
            string eventType,
            string message,
            int triggeredByUserId)
        {
            // Recipients = ticket creator + assigned agent, minus whoever triggered the event
            var recipientIds = new HashSet<int> { ticketCreatorUserId };
            if (assignedAgentUserId.HasValue)
            {
                recipientIds.Add(assignedAgentUserId.Value);
            }
            recipientIds.Remove(triggeredByUserId);

            if (recipientIds.Count == 0) return;

            var recipients = await _context.Users
                .Where(u => recipientIds.Contains(u.Id))
                .ToListAsync();

            var triggeredByUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == triggeredByUserId);

            foreach (var recipient in recipients)
            {
                var notification = new Notification
                {
                    UserId = recipient.Id,
                    TicketId = ticketId,
                    TriggeredByUserId = triggeredByUserId,
                    EventType = eventType,
                    Message = message,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync(); // save individually so notification.Id is available for the push below

                // Push live via SignalR to this user's group - if they're not connected, this is a no-op
                await _hubContext.Clients.Group(NotificationHub.GroupNameForUser(recipient.Id)).SendAsync("ReceiveNotification", new
                {
                    id = notification.Id,
                    ticketId = notification.TicketId,
                    eventType = notification.EventType,
                    message = notification.Message,
                    isRead = notification.IsRead,
                    createdAt = notification.CreatedAt,
                    triggeredByUserName = triggeredByUser?.FullName
                });

                // Email - fire and forget style try/catch so a mail server hiccup never blocks the actual ticket action
                if (!string.IsNullOrWhiteSpace(recipient.Email))
                {
                    try
                    {
                        await _emailService.SendEmailAsync(
                            recipient.Email,
                            $"NexusHub - Ticket #{ticketId} update",
                            $"<p>{message}</p><p>Ticket #{ticketId}</p>"
                        );
                    }
                    catch
                    {
                        // Notification + in-app push already succeeded; don't let email failure bubble up
                    }
                }
            }
        }
    }
}