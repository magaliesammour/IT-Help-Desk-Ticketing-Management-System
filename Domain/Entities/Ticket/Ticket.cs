namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class Ticket
    {
        public int Id { get; set; }
        public string TicketDescription { get; set; } = string.Empty;
        public DateTime TicketDate { get; set; } = DateTime.UtcNow;

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public int UserId { get; set; }

        public ICollection<TicketStatus> StatusHistory { get; set; } = new List<TicketStatus>();
        public ICollection<TicketPriority> PriorityHistory { get; set; } = new List<TicketPriority>();
        public ICollection<TicketUser> AssignmentHistory { get; set; } = new List<TicketUser>();
        public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
        public ICollection<TicketAttachment> Attachments { get; set; } = new List<TicketAttachment>();
        public int? AssetId { get; set; }
    }
}