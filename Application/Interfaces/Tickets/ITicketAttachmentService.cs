using ItHelpDesk.Application.DTOs.Tickets;
using Microsoft.AspNetCore.Http;

namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface ITicketAttachmentService
    {
        Task<TicketAttachmentDto?> UploadToTicketAsync(int ticketId, IFormFile file, int currentUserId, int currentRoleId);
        Task<TicketAttachmentDto?> UploadToCommentAsync(int commentId, IFormFile file, int currentUserId, int currentRoleId);
        Task<List<TicketAttachmentDto>> GetAttachmentsForTicketAsync(int ticketId, int currentUserId, int currentRoleId);
        Task<(byte[] Content, string FileName, string ContentType)?> DownloadAttachmentAsync(int attachmentId, int currentUserId, int currentRoleId);
        Task<bool> DeleteAttachmentAsync(int attachmentId, int currentUserId, int currentRoleId);
    }
}