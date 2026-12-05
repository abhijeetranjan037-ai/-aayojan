using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Repositories;

public sealed class BookingRepository(AppDbContext context)
    : Repository<Booking>(context), IBookingRepository
{
    public async Task<Booking?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(b => b.Event)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<Booking?> GetUserEventBookingAsync(
        string userId,
        int eventId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Include(b => b.Event)
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.UserId == userId && b.EventId == eventId, cancellationToken);

    public async Task<Booking?> GetNextWaitlistedAsync(
        int eventId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Include(b => b.User)
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Booking>> GetWaitlistedOrderedAsync(
        int eventId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<int> GetConfirmedCountAsync(
        int eventId,
        CancellationToken cancellationToken = default)
        => await DbSet.CountAsync(
            b => b.EventId == eventId && b.Status == BookingStatus.Confirmed,
            cancellationToken);

    public async Task<int> GetMaxWaitlistPositionAsync(
        int eventId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
            .MaxAsync(b => (int?)b.WaitlistPosition, cancellationToken) ?? 0;

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetUserBookingsPagedAsync(
        string userId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = DbSet
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.User)
            .Where(b => b.UserId == userId);

        if (status.HasValue)
        {
            q = q.Where(b => b.Status == status.Value);
        }

        q = q.OrderByDescending(b => b.BookedAtUtc);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Booking> Items, int TotalCount)> GetEventBookingsPagedAsync(
        int eventId,
        BookingStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var q = DbSet
            .AsNoTracking()
            .Include(b => b.Event)
            .Include(b => b.User)
            .Where(b => b.EventId == eventId);

        if (status.HasValue)
        {
            q = q.Where(b => b.Status == status.Value);
        }

        q = q.OrderBy(b => b.Status)
            .ThenBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAtUtc);

        var totalCount = await q.CountAsync(cancellationToken);
        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
