namespace ItHelpDesk.Application.Helpers
{
    public static class SlaHelper
    {
        // How long a ticket has, by priority, before it breaches SLA
        private static readonly Dictionary<string, TimeSpan> Durations = new()
        {
            ["Critical"] = TimeSpan.FromHours(4),
            ["High"] = TimeSpan.FromHours(8),
            ["Medium"] = TimeSpan.FromHours(24),
            ["Low"] = TimeSpan.FromHours(72),
        };

        public static TimeSpan GetDuration(string priorityDescription)
        {
            return Durations.TryGetValue(priorityDescription, out var d) ? d : TimeSpan.FromHours(24);
        }

        // Deadline is always computed from the ticket's CURRENT priority, so if
        // priority changes, the deadline shifts automatically - no stale deadlines
        public static DateTime GetDeadline(DateTime ticketDate, string priorityDescription)
        {
            return ticketDate + GetDuration(priorityDescription);
        }

        // "Completed" once Resolved/Closed (SLA no longer applies)
        public static string GetStatus(DateTime ticketDate, string priorityDescription, string currentStatusDescription, DateTime nowUtc)
        {
            if (currentStatusDescription == "Resolved" || currentStatusDescription == "Closed")
                return "Completed";

            var deadline = GetDeadline(ticketDate, priorityDescription);
            if (nowUtc >= deadline) return "Breached";

            var duration = GetDuration(priorityDescription);
            var remaining = deadline - nowUtc;
            if (remaining.TotalSeconds <= duration.TotalSeconds * 0.2) return "Warning";
            return "Safe";
        }
    }
}