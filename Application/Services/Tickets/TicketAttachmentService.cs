using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class TicketAttachmentService : ITicketAttachmentService
    {
        private readonly AppDbContext _context;
        private readonly IFileStorageService _fileStorageService;

        // Role IDs, matching the same mapping used in TicketController.CurrentRoleId
        private const int RoleEmployee = 1;
        private const int RoleItAgent = 2;
        private const int RoleManager = 3;
        private const int RoleAdmin = 4;

        public TicketAttachmentService(AppDbContext context, IFileStorageService fileStorageService)
        {
            _context = context;
            _fileStorageService = fileStorageService;
        }

        public async Task<TicketAttachmentDto?> UploadToTicketAsync(int ticketId, IFormFile file, int currentUserId, int currentRoleId)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
            if (ticket == null) return null;

            // Employees may only attach files to their own tickets
            if (currentRoleId == RoleEmployee && ticket.UserId != currentUserId)
                return null;

            var validation = _fileStorageService.ValidateFile(file.FileName, file.Length);
            if (!validation.IsValid)
                throw new InvalidOperationException(validation.ErrorMessage);

            var attachment = await SaveAndBuildEntityAsync(ticketId, null, file, currentUserId);

            return await ToDtoAsync(attachment, false);
        }

        public async Task<TicketAttachmentDto?> UploadToCommentAsync(int commentId, IFormFile file, int currentUserId, int currentRoleId)
        {
            var comment = await _context.TicketComments
                .Include(c => c.Ticket)
                .FirstOrDefaultAsync(c => c.Id == commentId);
            if (comment == null || comment.Ticket == null) return null;

            // Employees may only attach to their own tickets, and can never attach to internal comments
            if (currentRoleId == RoleEmployee)
            {
                if (comment.Ticket.UserId != currentUserId) return null;
                if (comment.IsInternal) return null;
            }

            var validation = _fileStorageService.ValidateFile(file.FileName, file.Length);
            if (!validation.IsValid)
                throw new InvalidOperationException(validation.ErrorMessage);

            var attachment = await SaveAndBuildEntityAsync(comment.TicketId, commentId, file, currentUserId);

            return await ToDtoAsync(attachment, comment.IsInternal);
        }

        public async Task<List<TicketAttachmentDto>> GetAttachmentsForTicketAsync(int ticketId, int currentUserId, int currentRoleId)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId);
            if (ticket == null) return new List<TicketAttachmentDto>();

            if (currentRoleId == RoleEmployee && ticket.UserId != currentUserId)
                return new List<TicketAttachmentDto>();

            var query = _context.TicketAttachments
                .Include(a => a.TicketComment)
                .Include(a => a.UploadedByUser)
                .Where(a => a.TicketId == ticketId);

            // Employees never see attachments tied to internal comments
            if (currentRoleId == RoleEmployee)
            {
                query = query.Where(a => a.TicketComment == null || !a.TicketComment.IsInternal);
            }

            var attachments = await query.OrderByDescending(a => a.UploadedAt).ToListAsync();

            return attachments.Select(a => new TicketAttachmentDto
            {
                Id = a.Id,
                TicketId = a.TicketId,
                TicketCommentId = a.TicketCommentId,
                FileName = a.FileName,
                ContentType = a.ContentType,
                FileSizeBytes = a.FileSizeBytes,
                FileUrl = $"/api/TicketAttachment/download/{a.Id}",
                UploadedByUserId = a.UploadedByUserId,
                UploadedByUserName = a.UploadedByUser?.FullName,
                UploadedAt = a.UploadedAt,
                IsInternal = a.TicketComment?.IsInternal ?? false
            }).ToList();
        }

        public async Task<(byte[] Content, string FileName, string ContentType)?> DownloadAttachmentAsync(int attachmentId, int currentUserId, int currentRoleId)
        {
            var attachment = await _context.TicketAttachments
                .Include(a => a.Ticket)
                .Include(a => a.TicketComment)
                .FirstOrDefaultAsync(a => a.Id == attachmentId);
            if (attachment == null || attachment.Ticket == null) return null;

            if (currentRoleId == RoleEmployee)
            {
                if (attachment.Ticket.UserId != currentUserId) return null;
                if (attachment.TicketComment?.IsInternal == true) return null;
            }

            var physicalPath = _fileStorageService.GetPhysicalPath(attachment.StoragePath);
            if (!File.Exists(physicalPath)) return null;

            var content = await File.ReadAllBytesAsync(physicalPath);
            return (content, attachment.FileName, attachment.ContentType);
        }

        public async Task<bool> DeleteAttachmentAsync(int attachmentId, int currentUserId, int currentRoleId)
        {
            var attachment = await _context.TicketAttachments.FirstOrDefaultAsync(a => a.Id == attachmentId);
            if (attachment == null) return false;

            // Only the uploader or a Manager/Admin can delete an attachment
            var isPrivileged = currentRoleId == RoleManager || currentRoleId == RoleAdmin;
            if (!isPrivileged && attachment.UploadedByUserId != currentUserId)
                return false;

            _fileStorageService.DeleteFile(attachment.StoragePath);
            _context.TicketAttachments.Remove(attachment);
            await _context.SaveChangesAsync();

            return true;
        }

        private async Task<TicketAttachment> SaveAndBuildEntityAsync(int ticketId, int? commentId, IFormFile file, int currentUserId)
        {
            using var stream = file.OpenReadStream();
            var storagePath = await _fileStorageService.SaveFileAsync(ticketId, file.FileName, stream);

            var attachment = new TicketAttachment
            {
                TicketId = ticketId,
                TicketCommentId = commentId,
                FileName = file.FileName,
                ContentType = file.ContentType,
                FileSizeBytes = file.Length,
                StoragePath = storagePath,
                UploadedByUserId = currentUserId,
                UploadedAt = DateTime.UtcNow
            };

            _context.TicketAttachments.Add(attachment);
            await _context.SaveChangesAsync();

            return attachment;
        }

        private Task<TicketAttachmentDto> ToDtoAsync(TicketAttachment attachment, bool isInternal)
        {
            return Task.FromResult(new TicketAttachmentDto
            {
                Id = attachment.Id,
                TicketId = attachment.TicketId,
                TicketCommentId = attachment.TicketCommentId,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                FileSizeBytes = attachment.FileSizeBytes,
                FileUrl = $"/api/TicketAttachment/download/{attachment.Id}",
                UploadedByUserId = attachment.UploadedByUserId,
                UploadedAt = attachment.UploadedAt,
                IsInternal = isInternal
            });
        }
    }
}