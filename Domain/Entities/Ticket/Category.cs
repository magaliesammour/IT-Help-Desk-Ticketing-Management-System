namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class Category
    {
        public int Id { get; set; }
        public string CategoryDescription { get; set; } = string.Empty;
    }
}