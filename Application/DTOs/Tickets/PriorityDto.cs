namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class PriorityDto
    {
        public int Id { get; set; }
        public string PriorityDescription { get; set; } = string.Empty;
    }

    public class CreatePriorityDto
    {
        public string PriorityDescription { get; set; } = string.Empty;
    }

    public class UpdatePriorityDto
    {
        public string PriorityDescription { get; set; } = string.Empty;
    }
}