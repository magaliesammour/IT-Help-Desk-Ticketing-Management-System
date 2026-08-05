namespace ItHelpDesk.Application.DTOs.Tickets
{
    public class AgentWorkloadDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public int AssignedCount { get; set; }
    }
}