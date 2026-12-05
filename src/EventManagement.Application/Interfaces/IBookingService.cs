using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Interfaces;

public interface IBookingService
{
    Task<BookingDto> BookEventAsync(
        int eventId,
        string userId,
        CancellationToken cancellationToken = default);

    Task<BookingDto> CancelBookingAsync(
        int bookingId,
        string currentUserId,
        bool isAdmin,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetMyBookingsAsync(
        string userId,
        BookingStatus? status = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    Task<BookingDto> GetByIdAsync(
        int bookingId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<PagedResult<BookingDto>> GetEventBookingsAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        BookingStatus? status = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<BookingDto> MarkAttendanceAsync(
        int bookingId,
        bool attended,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
