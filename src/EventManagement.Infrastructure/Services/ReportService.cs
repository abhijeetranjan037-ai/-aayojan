using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public sealed class ReportService(AppDbContext context) : IReportService
{
    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await context.Users.CountAsync(cancellationToken);
        var activeUsers = await context.Users.CountAsync(u => u.IsActive, cancellationToken);

        var events = await context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .ToListAsync(cancellationToken);

        var totalConfirmed = events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed));
        var totalWaitlisted = events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted));
        var totalCancelled = events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Cancelled));
        var totalAttended = events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed && b.Attended));

        var overallAttendanceRate = totalConfirmed == 0
            ? 0
            : Math.Round((double)totalAttended / totalConfirmed * 100, 2);

        var categoryMetrics = events
            .GroupBy(e => new { e.CategoryId, CategoryName = e.Category.Name })
            .Select(g => new CategoryMetricDto(
                g.Key.CategoryId,
                g.Key.CategoryName,
                g.Count(),
                g.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed))))
            .OrderByDescending(c => c.EventCount)
            .ToList();

        var topEvents = events
            .Select(MapEventAttendance)
            .OrderByDescending(r => r.ConfirmedCount)
            .ThenBy(r => r.StartDateUtc)
            .Take(10)
            .ToList();

        return new AdminDashboardDto(
            totalUsers,
            activeUsers,
            events.Count,
            events.Count(e => e.Status == EventStatus.Draft),
            events.Count(e => e.Status == EventStatus.Published),
            events.Count(e => e.Status == EventStatus.Cancelled),
            events.Count(e => e.Status == EventStatus.Completed),
            totalConfirmed,
            totalWaitlisted,
            totalCancelled,
            overallAttendanceRate,
            categoryMetrics,
            topEvents);
    }

    public async Task<OrganiserDashboardDto> GetOrganiserDashboardAsync(
        string organiserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var q = context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .AsQueryable();

        if (!isAdmin)
        {
            q = q.Where(e => e.OrganiserId == organiserId);
        }

        var events = await q.ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;

        var upcoming = events
            .Where(e => e.Status == EventStatus.Published && e.StartDateUtc >= now)
            .OrderBy(e => e.StartDateUtc)
            .Take(10)
            .Select(MapEventAttendance)
            .ToList();

        return new OrganiserDashboardDto(
            events.Count,
            events.Count(e => e.Status == EventStatus.Draft),
            events.Count(e => e.Status == EventStatus.Published),
            events.Count(e => e.Status == EventStatus.Cancelled),
            events.Count(e => e.Status == EventStatus.Completed),
            events.Sum(e => e.Capacity),
            events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed)),
            events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted)),
            events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed && b.Attended)),
            upcoming);
    }

    public async Task<IReadOnlyList<EventAttendanceReportDto>> GetAttendanceReportAsync(
        string currentUserId,
        bool isAdmin,
        int? eventId = null,
        CancellationToken cancellationToken = default)
    {
        var q = context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .AsQueryable();

        if (eventId.HasValue)
        {
            q = q.Where(e => e.Id == eventId.Value);
        }
        else if (!isAdmin)
        {
            q = q.Where(e => e.OrganiserId == currentUserId);
        }

        var events = await q
            .OrderByDescending(e => e.StartDateUtc)
            .ToListAsync(cancellationToken);

        if (eventId.HasValue)
        {
            if (events.Count == 0)
            {
                throw new NotFoundException($"Event with ID {eventId.Value} was not found.");
            }
            if (!isAdmin && events[0].OrganiserId != currentUserId)
            {
                throw new ForbiddenException("You can only view attendance reports for events you organise.");
            }
        }

        return events.Select(MapEventAttendance).ToList();
    }

    private static EventAttendanceReportDto MapEventAttendance(Domain.Entities.Event e)
    {
        var confirmed = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        var waitlisted = e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);
        var cancelled = e.Bookings.Count(b => b.Status == BookingStatus.Cancelled);
        var attended = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed && b.Attended);

        var occupancyRate = e.Capacity == 0 ? 0 : Math.Round((double)confirmed / e.Capacity * 100, 2);
        var attendanceRate = confirmed == 0 ? 0 : Math.Round((double)attended / confirmed * 100, 2);

        return new EventAttendanceReportDto(
            e.Id,
            e.Title,
            e.Category.Name,
            e.Organiser.FullName,
            e.Status,
            e.StartDateUtc,
            e.Capacity,
            confirmed,
            waitlisted,
            cancelled,
            attended,
            occupancyRate,
            attendanceRate);
    }
}
