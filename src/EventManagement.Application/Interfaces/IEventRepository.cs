using EventManagement.Application.DTOs.Events;
using EventManagement.Domain.Entities;

namespace EventManagement.Application.Interfaces;

public interface IEventRepository : IRepository<Event>
{
    Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
        EventQueryDto query,
        string? organiserIdFilter = null,
        bool onlyPublicStatuses = false,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetActiveBookingsWithUserAsync(
        int eventId,
        CancellationToken cancellationToken = default);
}
