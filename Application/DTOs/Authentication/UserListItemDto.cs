namespace ItHelpDesk.Application.DTOs.User
{
    public class UserListItemDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public bool IsEmailVerified { get; set; }
    }
}