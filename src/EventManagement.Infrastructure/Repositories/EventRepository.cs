using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Repositories;

public sealed class EventRepository(AppDbContext context)
    : Repository<Event>(context), IEventRepository
{
    public async Task<Event?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
        EventQueryDto query,
        string? organiserIdFilter = null,
        bool onlyPublicStatuses = false,
        CancellationToken cancellationToken = default)
    {
        var q = DbSet
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(organiserIdFilter))
        {
            q = q.Where(e => e.OrganiserId == organiserIdFilter);
        }

        if (onlyPublicStatuses)
        {
            q = q.Where(e => e.Status == EventStatus.Published || e.Status == EventStatus.Completed);
        }

        if (query.Status.HasValue)
        {
            if (onlyPublicStatuses && query.Status.Value == EventStatus.Draft)
            {
                return ([], 0);
            }
            q = q.Where(e => e.Status == query.Status.Value);
        }

        if (query.CategoryId.HasValue)
        {
            q = q.Where(e => e.CategoryId == query.CategoryId.Value);
        }

        if (query.IsVirtual.HasValue)
        {
            q = q.Where(e => e.IsVirtual == query.IsVirtual.Value);
        }

        if (query.FromDateUtc.HasValue)
        {
            q = q.Where(e => e.StartDateUtc >= query.FromDateUtc.Value);
        }

        if (query.ToDateUtc.HasValue)
        {
            q = q.Where(e => e.StartDateUtc <= query.ToDateUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(e =>
                e.Title.Contains(term) ||
                e.Description.Contains(term) ||
                e.Location.Contains(term));
        }

        q = query.SortBy?.ToLowerInvariant() switch
        {
            "title" => query.SortDesc ? q.OrderByDescending(e => e.Title) : q.OrderBy(e => e.Title),
            "capacity" => query.SortDesc ? q.OrderByDescending(e => e.Capacity) : q.OrderBy(e => e.Capacity),
            "created" => query.SortDesc ? q.OrderByDescending(e => e.CreatedAtUtc) : q.OrderBy(e => e.CreatedAtUtc),
            _ => query.SortDesc ? q.OrderByDescending(e => e.StartDateUtc) : q.OrderBy(e => e.StartDateUtc)
        };

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Booking>> GetActiveBookingsWithUserAsync(
        int eventId,
        CancellationToken cancellationToken = default)
        => await Context.Bookings
            .Include(b => b.User)
            .Where(b => b.EventId == eventId &&
                        (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Waitlisted))
            .ToListAsync(cancellationToken);
}
