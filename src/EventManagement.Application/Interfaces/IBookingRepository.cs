using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Interfaces;

public interface IBookingRepository : IRepository<Booking>
{
    Task<Booking?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<Booking?> GetUserEventBookingAsync(string userId, int eventId, CancellationToken cancellationToken = default);
    Task<Booking?> GetNextWaitlistedAsync(int eventId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetWaitlistedOrderedAsync(int eventId, CancellationToken cancellationToken = default);
    Task<int> GetConfirmedCountAsync(int eventId, CancellationToken cancellationToken = default);
    Task<int> GetMaxWaitlistPositionAsync(int eventId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetUserBookingsPagedAsync(
        string userId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetEventBookingsPagedAsync(
        int eventId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
