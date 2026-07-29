using ItHelpDesk.Domain.Entities.Tickets;

namespace ItHelpDesk.Application.Permissions
{
    public static class TicketPermission
    {
        private const int Employee = 1;
        private const int ItAgent = 2;
        private const int Manager = 3;
        private const int Admin = 4;

        // Only Employees create tickets on behalf of customers.
        // Admin can also create (superuser). IT Agent and Manager cannot.
        public static bool CanCreate(int roleId)
            => roleId == Employee || roleId == Admin;

        // Employee only ever owns tickets they personally created.
        public static bool OwnsTicket(int roleId, int currentUserId, Ticket ticket)
            => roleId != Employee || ticket.UserId == currentUserId;

        // Is this IT Agent the one currently assigned to the ticket?
        
        public static bool IsAssignedAgent(int roleId, int currentUserId, int? assignedUserId)
            => roleId == ItAgent && assignedUserId.HasValue && assignedUserId.Value == currentUserId;

        // Editing description/category/customer: Admin always,
        // otherwise only while "Open" and only the owner (Employee).
        public static bool CanEdit(int roleId, int currentUserId, Ticket ticket, string currentStatusDescription)
        {
            if (roleId == Admin) return true;
            bool isOpen = currentStatusDescription == "Open";
            bool ownsIt = OwnsTicket(roleId, currentUserId, ticket);
            return isOpen && ownsIt;
        }

        public static bool CanChangeStatus(int roleId)
            => roleId == ItAgent || roleId == Manager || roleId == Admin;

        public static bool CanChangePriority(int roleId)
            => roleId == ItAgent || roleId == Manager || roleId == Admin;

        // Manager/Admin can assign a ticket to any agent.
        public static bool CanAssignToAnyone(int roleId)
            => roleId == Manager || roleId == Admin;

        // IT Agent can only "take" a ticket for themselves (self-assign),
        // and only if it's currently unassigned (new).
        public static bool CanSelfAssign(int roleId, int? currentAssignedUserId)
            => roleId == ItAgent && currentAssignedUserId == null;

        public static bool CanDelete(int roleId)
            => roleId == Admin;

        // Manager cannot delete, cannot create — view + assign + comment only.
        // Comment visibility: private comments are only visible to the
        // ticket's owner (Employee who created it) and the currently
        // assigned IT Agent. Everyone else only sees Public comments.
        public static bool CanViewPrivateComments(int roleId, int currentUserId, Ticket ticket, int? assignedUserId)
        {
            if (roleId == Admin) return true;
            bool isOwner = OwnsTicket(roleId, currentUserId, ticket);
            bool isAssignedAgent = IsAssignedAgent(roleId, currentUserId, assignedUserId);
            return isOwner || isAssignedAgent;
        }
    }
}