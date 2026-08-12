using ItHelpDesk.Application.DTOs.Tickets;

namespace ItHelpDesk.Application.Interfaces.Tickets
{
    public interface IReportService
    {
        Task<ReportsDataDto> GetReportsDataAsync();
    }
}