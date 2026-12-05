using EventManagement.Domain.Enums;

namespace EventManagement.Application.DTOs.Events;

public sealed record EventCategoryDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    bool IsActive);

public sealed record CreateCategoryRequestDto(
    string Name,
    string Slug,
    string? Description = null);

public sealed record EventQueryDto(
    string? Search = null,
    int? CategoryId = null,
    EventStatus? Status = null,
    bool? IsVirtual = null,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    string SortBy = "startDate",
    bool SortDesc = false,
    int Page = 1,
    int PageSize = 10);

public sealed record CreateEventRequestDto(
    string Title,
    string Description,
    string Location,
    bool IsVirtual,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    int Capacity,
    int CategoryId);

public sealed record UpdateEventRequestDto(
    string Title,
    string Description,
    string Location,
    bool IsVirtual,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    int Capacity,
    int CategoryId);

public sealed record EventDto(
    int Id,
    string Title,
    string Description,
    string Location,
    bool IsVirtual,
    DateTime StartDateUtc,
    DateTime EndDateUtc,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    int AvailableSeats,
    EventStatus Status,
    int CategoryId,
    string CategoryName,
    string CategorySlug,
    string OrganiserId,
    string OrganiserName,
    BookingStatus? CurrentUserBookingStatus,
    int? CurrentUserBookingId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
