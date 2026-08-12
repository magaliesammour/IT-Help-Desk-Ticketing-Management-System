using ItHelpDesk.Application.DTOs.Authentication;
using ItHelpDesk.Application.DTOs.Tickets;
namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface ITicketService
    {
        // Create a new ticket. Automatically starts as "Open" 
        Task<TicketDetailDto> CreateTicketAsync(CreateTicketDto dto, int currentUserId, int currentRoleId);
        // Filtered
        Task<List<TicketListItemDto>> GetFilteredTicketsAsync(TicketFilterDto filter, int currentUserId, int currentRoleId);
        // Full single ticket view
        Task<TicketDetailDto?> GetTicketByIdAsync(int ticketId, int currentUserId, int currentRoleId);
        // Edit: description/category/customer: only allowed while Open
        Task<bool> UpdateTicketAsync(int ticketId, UpdateTicketDto dto, int currentUserId, int currentRoleId);
        // Dedicated status-change endpoint: adds a new TicketStatus row
        Task<bool> ChangeStatusAsync(int ticketId, ChangeStatusDto dto, int currentUserId, int currentRoleId);
        // Dedicated priority-change endpoint: adds a new TicketPriority row
        Task<bool> ChangePriorityAsync(int ticketId, ChangePriorityDto dto, int currentUserId, int currentRoleId);
        // Dedicated assignment endpoint: adds a new TicketUser row.
        Task<bool> AssignTicketAsync(int ticketId, AssignTicketDto dto, int currentUserId, int currentRoleId);
        //delete: only allowed while Open, and only by the Admin
        Task<bool> DeleteTicketAsync(int ticketId, int currentUserId, int currentRoleId);
        Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(int currentUserId);
        Task<ItAgentDashboardDto> GetItAgentDashboardAsync(int currentUserId);
        Task<ManagerDashboardDto> GetManagerDashboardAsync();
        Task<bool> AddCommentAsync(int ticketId, AddCommentDto dto, int currentUserId, int currentRoleId);
        Task<TicketHistoryDto?> GetTicketHistoryAsync(int ticketId, int currentUserId, int currentRoleId);
        Task<bool> UnassignTicketAsync(int ticketId, int currentUserId, int currentRoleId);
        Task<AdminDashboardDto> GetAdminDashboardAsync();
    }
}