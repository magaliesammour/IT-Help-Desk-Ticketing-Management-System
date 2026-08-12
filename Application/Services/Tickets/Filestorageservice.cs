using ItHelpDesk.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace ItHelpDesk.Application.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly string _uploadsRootPath;
        private readonly long _maxFileSizeBytes;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp",
            ".pdf", ".docx", ".doc", ".xlsx", ".xls", ".txt"
        };

        public FileStorageService(IConfiguration configuration)
        {
            _uploadsRootPath = configuration["FileStorage:UploadsPath"]
                ?? Path.Combine(Directory.GetCurrentDirectory(), "Uploads");

            _maxFileSizeBytes = long.TryParse(configuration["FileStorage:MaxFileSizeBytes"], out var configuredMax)
                ? configuredMax
                : 10 * 1024 * 1024; // 10MB default

            if (!Directory.Exists(_uploadsRootPath))
            {
                Directory.CreateDirectory(_uploadsRootPath);
            }
        }

        public FileValidationResult ValidateFile(string fileName, long fileSizeBytes)
        {
            var extension = Path.GetExtension(fileName);

            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                return new FileValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"File type '{extension}' is not allowed. Allowed types: {string.Join(", ", AllowedExtensions)}"
                };
            }

            if (fileSizeBytes > _maxFileSizeBytes)
            {
                var maxMb = _maxFileSizeBytes / (1024 * 1024);
                return new FileValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"File exceeds the maximum allowed size of {maxMb}MB."
                };
            }

            if (fileSizeBytes <= 0)
            {
                return new FileValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "File is empty."
                };
            }

            return new FileValidationResult { IsValid = true };
        }

        public async Task<string> SaveFileAsync(int ticketId, string fileName, Stream fileContent)
        {
            var ticketFolder = Path.Combine(_uploadsRootPath, "tickets", ticketId.ToString());
            if (!Directory.Exists(ticketFolder))
            {
                Directory.CreateDirectory(ticketFolder);
            }

            // Prefix with a GUID so two people uploading "screenshot.png" don't collide
            var safeFileName = $"{Guid.NewGuid()}_{Path.GetFileName(fileName)}";
            var fullPath = Path.Combine(ticketFolder, safeFileName);

            using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await fileContent.CopyToAsync(fileStream);
            }

            // Store the relative path, not the absolute disk path -
            // keeps it portable if the server or uploads root ever moves.
            return Path.Combine("tickets", ticketId.ToString(), safeFileName).Replace("\\", "/");
        }

        public void DeleteFile(string storagePath)
        {
            var fullPath = GetPhysicalPath(storagePath);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        public string GetPhysicalPath(string storagePath)
        {
            return Path.Combine(_uploadsRootPath, storagePath.Replace("/", Path.DirectorySeparatorChar.ToString()));
        }

        public string GetFileUrl(string storagePath)
        {
            return $"/api/attachments/download/{Uri.EscapeDataString(storagePath)}";
        }
    }
}