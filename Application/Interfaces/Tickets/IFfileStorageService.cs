namespace ItHelpDesk.Application.Interfaces
{
    public class FileValidationResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public interface IFileStorageService
    {
        /// <summary>
        /// Validates a file against size and extension rules before saving.
        /// </summary>
        FileValidationResult ValidateFile(string fileName, long fileSizeBytes);

        /// <summary>
        /// Saves a file to disk under a ticket-specific folder and returns the relative storage path.
        /// </summary>
        Task<string> SaveFileAsync(int ticketId, string fileName, Stream fileContent);

        /// <summary>
        /// Deletes a file from disk given its stored relative path. Safe to call even if the file is already gone.
        /// </summary>
        void DeleteFile(string storagePath);

        /// <summary>
        /// Builds the full physical path on disk from a stored relative path, for reading/serving the file.
        /// </summary>
        string GetPhysicalPath(string storagePath);

        /// <summary>
        /// Builds the URL the frontend uses to fetch/download the file.
        /// </summary>
        string GetFileUrl(string storagePath);
    }
}