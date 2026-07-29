using ItHelpDesk.Application.DTOs.Tickets;

namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface IPriorityService
    {
        Task<List<PriorityDto>> GetAllPrioritiesAsync();
        Task<PriorityDto?> GetPriorityByIdAsync(int id);
        Task<PriorityDto> CreatePriorityAsync(CreatePriorityDto dto);
        Task<bool> UpdatePriorityAsync(int id, UpdatePriorityDto dto);
        Task<bool> DeletePriorityAsync(int id);
    }
}