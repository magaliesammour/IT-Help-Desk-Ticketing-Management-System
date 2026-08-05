using ItHelpDesk.Application.DTOs.User;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Email;
using ItHelpDesk.Domain.Entities.Authorization;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;


namespace ItHelpDesk.Application.Services
{
    // Handles Admin-side user management: listing all users, listing users still waiting on approval
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IAuditLogService _auditLogService;

        public UserService(AppDbContext context, IEmailService emailService, IAuditLogService auditLogService)
        {
            _context = context;
            _emailService = emailService;
            _auditLogService = auditLogService;
        }

        // Returns every user in the system 
        public async Task<List<UserListItemDto>> GetAllUsersAsync()
        {
            return await _context.Users
                .Include(u => u.Role)
                .OrderBy(u => u.FullName)
                .Select(u => new UserListItemDto
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    RoleName = u.Role.Name,
                    IsEmailVerified = u.IsEmailVerified
                })
                .ToListAsync();
        }


        // Returns only users who are stuck waiting on Admin action
        public async Task<List<PendingUserDto>> GetPendingUsersAsync()
        {
            return await _context.Users
                .Where(u => u.IsEmailVerified && u.ApprovalStatus == "Pending")
                .OrderBy(u => u.CreatedAt)
                .Select(u => new PendingUserDto
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();
        }

        // Approves a pending user AND assigns them their final role in one step 
        public async Task ApproveUserAsync(int userId, int roleId, int approvedByUserId)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                throw new InvalidOperationException("User not found.");
            }

            user.RoleId = roleId;
            user.ApprovalStatus = "Approved";
            user.ApprovedByUserId = approvedByUserId;
            user.ApprovedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            string emailBody = $@"
                <h2>Your NexusHub account has been approved!</h2>
                <p>Hi {user.FullName},</p>
                <p>Good news — your account has been reviewed and approved by an administrator. You can now log in and start using NexusHub.</p>";

            await _emailService.SendEmailAsync(user.Email, "Your NexusHub account is approved", emailBody);

            await _auditLogService.LogAsync(
                action: "UserApproved",
                entityType: "User",
                entityId: userId,
                ticketId: null,
                details: $"Approved as {(await _context.Roles.FindAsync(roleId))?.Name ?? "unknown role"}",
                performedByUserId: approvedByUserId
            );
        }

        // Rejects a pending user's account request. Doesn't delete the
        // account — just marks it Rejected
        public async Task RejectUserAsync(int userId, int rejectedByUserId)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                throw new InvalidOperationException("User not found.");
            }

            user.ApprovalStatus = "Rejected";
            user.ApprovedByUserId = rejectedByUserId;
            user.ApprovedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            string emailBody = $@"
        <h2>Update on your NexusHub account request</h2>
        <p>Hi {user.FullName},</p>
        <p>We're sorry, but your account request was not approved at this time. If you believe this is a mistake, please contact your administrator.</p>";

            await _emailService.SendEmailAsync(user.Email, "Update on your NexusHub account", emailBody);

            await _auditLogService.LogAsync(
                action: "UserRejected",
                entityType: "User",
                entityId: userId,
                ticketId: null,
                details: "Account request rejected",
                performedByUserId: rejectedByUserId
                );
        }
    }
}