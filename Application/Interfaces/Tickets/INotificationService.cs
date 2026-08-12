namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface INotificationService
    {
        /// <summary>
        /// Notifies the ticket creator and assigned agent (if any) about a ticket event,
        /// excluding whoever triggered the event. Creates a persisted Notification row,
        /// pushes it live via SignalR to any connected clients, and sends an email.
        /// </summary>
        Task NotifyTicketEventAsync(
            int ticketId,
            int ticketCreatorUserId,
            int? assignedAgentUserId,
            string eventType,
            string message,
            int triggeredByUserId);
    }
}