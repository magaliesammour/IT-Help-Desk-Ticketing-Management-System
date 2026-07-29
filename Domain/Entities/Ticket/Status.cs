namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class Status
    {
        public int Id { get; set; }
        public string StatusDescription { get; set; } = string.Empty;
    }
}