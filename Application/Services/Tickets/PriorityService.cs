using Microsoft.EntityFrameworkCore;
using ItHelpDesk.Application.DTOs.Tickets;
using ItHelpDesk.Application.Interfaces.Tickets;
using ItHelpDesk.Domain.Entities.Tickets;
using ItHelpDesk.Infrastructure.Data;

namespace ItHelpDesk.Application.Services.Tickets
{
    public class PriorityService : IPriorityService
    {
        private readonly AppDbContext _context;

        public PriorityService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<PriorityDto>> GetAllPrioritiesAsync()
        {
            return await _context.Priorities
                .Select(p => new PriorityDto
                {
                    Id = p.Id,
                    PriorityDescription = p.PriorityDescription
                })
                .ToListAsync();
        }

        public async Task<PriorityDto?> GetPriorityByIdAsync(int id)
        {
            var priority = await _context.Priorities.FindAsync(id);
            if (priority == null) return null;

            return new PriorityDto
            {
                Id = priority.Id,
                PriorityDescription = priority.PriorityDescription
            };
        }

        public async Task<PriorityDto> CreatePriorityAsync(CreatePriorityDto dto)
        {
            var priority = new Priority
            {
                PriorityDescription = dto.PriorityDescription
            };

            _context.Priorities.Add(priority);
            await _context.SaveChangesAsync();

            return new PriorityDto
            {
                Id = priority.Id,
                PriorityDescription = priority.PriorityDescription
            };
        }

        public async Task<bool> UpdatePriorityAsync(int id, UpdatePriorityDto dto)
        {
            var priority = await _context.Priorities.FindAsync(id);
            if (priority == null) return false;

            priority.PriorityDescription = dto.PriorityDescription;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeletePriorityAsync(int id)
        {
            var priority = await _context.Priorities.FindAsync(id);
            if (priority == null) return false;

            _context.Priorities.Remove(priority);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}