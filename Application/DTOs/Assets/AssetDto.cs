namespace ItHelpDesk.Application.DTOs
{
    public class AssetDto
    {
        public int Id { get; set; }
        public string AssetTag { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string AssetType { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? PurchaseDate { get; set; }
        public int? AssignedToUserId { get; set; }
        public string? AssignedToUserName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateAssetDto
    {
        public string AssetTag { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string AssetType { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public DateTime? PurchaseDate { get; set; }
    }

    public class UpdateAssetDto
    {
        public string AssetName { get; set; } = string.Empty;
        public string AssetType { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? PurchaseDate { get; set; }
    }

    public class AssignAssetDto
    {
        public int? UserId { get; set; }  
    }

    public class AssetTicketHistoryDto
    {
        public int TicketId { get; set; }
        public string TicketDescription { get; set; } = string.Empty;
        public string CurrentStatusDescription { get; set; } = string.Empty;
        public DateTime TicketDate { get; set; }
    }
}