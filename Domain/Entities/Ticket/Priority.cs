namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class Priority
    {
        public int Id { get; set; }
        public string PriorityDescription { get; set; } = string.Empty;
    }
}