namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class CustomerDto
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }
        public bool CustomerIsCompany { get; set; }
        public int TicketCount { get; set; }
    }
    public class CreateCustomerDto
    {
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public bool CustomerIsCompany { get; set; }
    }
}