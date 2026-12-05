using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Reports;

public sealed record NotificationDto(
    int Id,
    int? EventId,
    NotificationType Type,
    string Subject,
    string Message,
    bool IsSent,
    DateTime? SentAtUtc,
    bool IsRead,
    DateTime CreatedAtUtc);

public sealed record AdminDashboardDto(
    int TotalUsers,
    int ActiveUsers,
    int TotalEvents,
    int DraftEvents,
    int PublishedEvents,
    int CancelledEvents,
    int CompletedEvents,
    int TotalConfirmedBookings,
    int TotalWaitlistedBookings,
    int TotalCancelledBookings,
    double OverallAttendanceRatePercent,
    IReadOnlyList<CategoryMetricDto> EventsByCategory,
    IReadOnlyList<EventAttendanceReportDto> TopEvents);

public sealed record OrganiserDashboardDto(
    int TotalMyEvents,
    int DraftEvents,
    int PublishedEvents,
    int CancelledEvents,
    int CompletedEvents,
    int TotalCapacity,
    int TotalConfirmedBookings,
    int TotalWaitlistedBookings,
    int TotalAttended,
    IReadOnlyList<EventAttendanceReportDto> UpcomingEvents);

public sealed record CategoryMetricDto(
    int CategoryId,
    string CategoryName,
    int EventCount,
    int ConfirmedBookings);

public sealed record EventAttendanceReportDto(
    int EventId,
    string Title,
    string CategoryName,
    string OrganiserName,
    EventStatus Status,
    DateTime StartDateUtc,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    int CancelledCount,
    int AttendedCount,
    double OccupancyRatePercent,
    double AttendanceRatePercent);

public sealed record UpdateUserRoleRequestDto(string Role);

public sealed record UpdateUserStatusRequestDto(bool IsActive);
