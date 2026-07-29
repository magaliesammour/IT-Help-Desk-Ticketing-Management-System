namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class CreateTicketDto
    {
        public string TicketDescription { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int CustomerId { get; set; }
        public int PriorityId { get; set; }   // initial priority, set at creation
        // StatusId is not included: every new ticket is automatically assigned.
    }
}