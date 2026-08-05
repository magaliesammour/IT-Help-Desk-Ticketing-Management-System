namespace ItHelpDesk.Domain.Entities
{
    public class Asset
    {
        public int Id { get; set; }
        public string AssetTag { get; set; } = string.Empty;      
        public string AssetName { get; set; } = string.Empty;      
        public string AssetType { get; set; } = string.Empty;      
        public string? SerialNumber { get; set; }
        public string Status { get; set; } = "In Use";             
        public DateTime? PurchaseDate { get; set; }
        public int? AssignedToUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}