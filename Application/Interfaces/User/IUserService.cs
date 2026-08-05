using ItHelpDesk.Application.DTOs.User;

namespace ItHelpDesk.Application.Interfaces
{
    public interface IUserService
    {
        Task<List<UserListItemDto>> GetAllUsersAsync();
        Task<List<PendingUserDto>> GetPendingUsersAsync();
        Task ApproveUserAsync(int userId, int roleId, int approvedByUserId);
        Task RejectUserAsync(int userId, int rejectedByUserId);
    }
}