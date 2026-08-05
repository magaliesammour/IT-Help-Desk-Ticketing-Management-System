using ItHelpDesk.Application.DTOs;

namespace ItHelpDesk.Application.Interfaces
{
    public interface IAssetService
    {

        Task<List<AssetDto>> GetAllAssetsAsync();
        Task<AssetDto?> GetAssetByIdAsync(int id);
        Task<AssetDto?> GetAssetByTagAsync(string assetTag);
        Task<AssetDto> CreateAssetAsync(CreateAssetDto dto, int currentUserId);
        Task<bool> UpdateAssetAsync(int id, UpdateAssetDto dto, int currentUserId);
        Task<bool> AssignAssetAsync(int id, AssignAssetDto dto, int currentUserId);
        Task<bool> DeleteAssetAsync(int id, int currentUserId);
        Task<List<AssetTicketHistoryDto>> GetAssetTicketHistoryAsync(int assetId);
    }
}