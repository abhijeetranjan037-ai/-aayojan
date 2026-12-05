using EventManagement.Application.DTOs.Reports;

namespace EventManagement.Application.Interfaces;

public interface IReportService
{
    Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
    Task<OrganiserDashboardDto> GetOrganiserDashboardAsync(string organiserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EventAttendanceReportDto>> GetAttendanceReportAsync(
        string currentUserId,
        bool isAdmin,
        int? eventId = null,
        CancellationToken cancellationToken = default);
}
