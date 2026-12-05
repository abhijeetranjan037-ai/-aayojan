using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Bookings;

public sealed record CreateBookingRequestDto(int EventId);

public sealed record CancelBookingRequestDto(string? Reason = null);

public sealed record MarkAttendanceRequestDto(bool Attended);

public sealed record BookingDto(
    int Id,
    string BookingReference,
    int EventId,
    string EventTitle,
    string EventLocation,
    bool EventIsVirtual,
    DateTime EventStartDateUtc,
    DateTime EventEndDateUtc,
    EventStatus EventStatus,
    string UserId,
    string ParticipantName,
    string ParticipantEmail,
    BookingStatus Status,
    int? WaitlistPosition,
    bool Attended,
    DateTime BookedAtUtc,
    DateTime? PromotedAtUtc,
    DateTime? CancelledAtUtc,
    string? CancellationReason);
