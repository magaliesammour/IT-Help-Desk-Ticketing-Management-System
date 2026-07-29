namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class TicketListItemDto
    {
        public int Id { get; set; }
        public string TicketDescription { get; set; } = string.Empty;
        public DateTime TicketDate { get; set; }

        public string CategoryDescription { get; set; } = string.Empty;
        public string CurrentStatusDescription { get; set; } = string.Empty;
        public string CurrentPriorityDescription { get; set; } = string.Empty;

        public int? AssignedUserId { get; set; }
    }
}