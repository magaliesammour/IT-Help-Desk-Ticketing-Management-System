namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class EmployeeDashboardDto
    {
        public int TotalTicketsCreated { get; set; }
        public int OpenTickets { get; set; }
        public int InProgressTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public int ClosedTickets { get; set; }
        public List<TicketListItemDto> RecentTickets { get; set; } = new();
    }
}