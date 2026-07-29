namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class UpdateTicketDto
    {
        public string TicketDescription { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int CustomerId { get; set; }
    }
}