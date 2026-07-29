namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class Customer
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public bool CustomerIsCompany { get; set; }
    }
}