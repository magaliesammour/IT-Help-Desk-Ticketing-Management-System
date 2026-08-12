using ItHelpDesk.Domain.Entities.Authorization;

namespace ItHelpDesk.Domain.Entities.Tickets
{
    public class TeamMember
    {
        public int TeamId { get; set; }
        public Team? Team { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        // The Team Leader has elevated permission: they can close tickets
        // for their team once the whole team has finished the work
        public bool IsLeader { get; set; } = false;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}