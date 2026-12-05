using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EventManagement.Application.Services;

public sealed class EventService(
    IUnitOfWork unitOfWork,
    INotificationService notificationService,
    IUserLookupService userLookupService,
    ILogger<EventService> logger) : IEventService
{
    public async Task<PagedResult<EventDto>> GetEventsAsync(
        EventQueryDto query,
        string currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default)
    {
        var onlyPublicStatuses = !isAdmin && !isOrganiser;
        var (items, totalCount) = await unitOfWork.Events.GetPagedAsync(
            query,
            organiserIdFilter: null,
            onlyPublicStatuses: onlyPublicStatuses,
            cancellationToken);

        // Organisers should only see non-public events that they own; filter out others' Drafts if any slipped in.
        var filteredItems = (!isAdmin && isOrganiser)
            ? items.Where(e => e.Status == EventStatus.Published
                               || e.Status == EventStatus.Completed
                               || e.OrganiserId == currentUserId)
                   .ToList()
            : items;

        return new PagedResult<EventDto>
        {
            Items = filteredItems.Select(e => MapToDto(e, currentUserId)).ToList(),
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, 50),
            TotalCount = totalCount
        };
    }

    public async Task<PagedResult<EventDto>> GetMyEventsAsync(
        EventQueryDto query,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await unitOfWork.Events.GetPagedAsync(
            query,
            organiserIdFilter: isAdmin ? null : currentUserId,
            onlyPublicStatuses: false,
            cancellationToken);

        return new PagedResult<EventDto>
        {
            Items = items.Select(e => MapToDto(e, currentUserId)).ToList(),
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, 50),
            TotalCount = totalCount
        };
    }

    public async Task<EventDto> GetByIdAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (entity.Status == EventStatus.Draft && !isAdmin && (!isOrganiser || entity.OrganiserId != currentUserId))
        {
            throw new ForbiddenException("You do not have permission to view this draft event.");
        }

        return MapToDto(entity, currentUserId);
    }

    public async Task<EventDto> CreateAsync(
        CreateEventRequestDto request,
        string organiserId,
        CancellationToken cancellationToken = default)
    {
        var category = await unitOfWork.Categories.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Event category with ID {request.CategoryId} was not found.");

        if (!category.IsActive)
        {
            throw new BadRequestException("Selected event category is inactive.");
        }

        var organiser = await userLookupService.GetByIdAsync(organiserId, cancellationToken)
            ?? throw new NotFoundException("Organiser account was not found.");

        var entity = new Event
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Location = request.Location.Trim(),
            IsVirtual = request.IsVirtual,
            StartDateUtc = request.StartDateUtc,
            EndDateUtc = request.EndDateUtc,
            Capacity = request.Capacity,
            Status = EventStatus.Draft,
            CategoryId = category.Id,
            Category = category,
            OrganiserId = organiser.Id,
            CreatedAtUtc = DateTime.UtcNow
        };

        await unitOfWork.Events.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Event {EventId} ('{Title}') created in Draft by {OrganiserId}", entity.Id, entity.Title, organiserId);
        var loaded = await unitOfWork.Events.GetByIdWithDetailsAsync(entity.Id, cancellationToken) ?? entity;
        return MapToDto(loaded, organiserId);
    }

    public async Task<EventDto> UpdateAsync(
        int eventId,
        UpdateEventRequestDto request,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        EnsureOwnershipOrAdmin(entity, currentUserId, isAdmin);

        if (entity.Status is EventStatus.Cancelled or EventStatus.Completed)
        {
            throw new BadRequestException($"Cannot edit an event that is already {entity.Status}.");
        }

        var confirmedCount = entity.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        if (request.Capacity < confirmedCount)
        {
            throw new BadRequestException(
                $"Capacity ({request.Capacity}) cannot be less than current confirmed bookings ({confirmedCount}).");
        }

        var category = await unitOfWork.Categories.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Event category with ID {request.CategoryId} was not found.");

        if (!category.IsActive)
        {
            throw new BadRequestException("Selected event category is inactive.");
        }

        entity.Title = request.Title.Trim();
        entity.Description = request.Description.Trim();
        entity.Location = request.Location.Trim();
        entity.IsVirtual = request.IsVirtual;
        entity.StartDateUtc = request.StartDateUtc;
        entity.EndDateUtc = request.EndDateUtc;
        entity.Capacity = request.Capacity;
        entity.CategoryId = category.Id;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        unitOfWork.Events.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var reloaded = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken) ?? entity;
        return MapToDto(reloaded, currentUserId);
    }

    public async Task DeleteAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        EnsureOwnershipOrAdmin(entity, currentUserId, isAdmin);

        var hasActiveBookings = entity.Bookings.Any(b => b.Status is BookingStatus.Confirmed or BookingStatus.Waitlisted);
        if (hasActiveBookings)
        {
            throw new BadRequestException("Cannot delete an event with active bookings. Cancel the event instead so participants are notified.");
        }

        unitOfWork.Events.Remove(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Event {EventId} deleted by {UserId}", eventId, currentUserId);
    }

    public async Task<EventDto> PublishAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        EnsureOwnershipOrAdmin(entity, currentUserId, isAdmin);

        if (entity.Status != EventStatus.Draft)
        {
            throw new BadRequestException($"Only Draft events can be published. Current status: {entity.Status}.");
        }

        if (entity.EndDateUtc <= DateTime.UtcNow)
        {
            throw new BadRequestException("Cannot publish an event whose end date is in the past.");
        }

        entity.Status = EventStatus.Published;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        unitOfWork.Events.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Event {EventId} published by {UserId}", eventId, currentUserId);
        return MapToDto(entity, currentUserId);
    }

    public async Task<EventDto> CancelAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        EnsureOwnershipOrAdmin(entity, currentUserId, isAdmin);

        if (entity.Status is EventStatus.Cancelled or EventStatus.Completed)
        {
            throw new BadRequestException($"Event is already {entity.Status}.");
        }

        var activeBookings = await unitOfWork.Events.GetActiveBookingsWithUserAsync(eventId, cancellationToken);
        var now = DateTime.UtcNow;

        entity.Status = EventStatus.Cancelled;
        entity.UpdatedAtUtc = now;
        unitOfWork.Events.Update(entity);

        foreach (var booking in activeBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.WaitlistPosition = null;
            booking.CancelledAtUtc = now;
            booking.CancellationReason = "Event cancelled by organiser.";
            booking.UpdatedAtUtc = now;
            unitOfWork.Bookings.Update(booking);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var booking in activeBookings)
        {
            if (!string.IsNullOrWhiteSpace(booking.User?.Email))
            {
                await notificationService.SendAsync(
                    booking.UserId,
                    booking.User.Email,
                    NotificationType.EventCancelled,
                    $"Event Cancelled: {entity.Title}",
                    $"We regret to inform you that '{entity.Title}' scheduled for {entity.StartDateUtc:u} has been cancelled.",
                    entity.Id,
                    cancellationToken);
            }
        }

        logger.LogInformation("Event {EventId} cancelled by {UserId}; {Count} bookings cancelled", eventId, currentUserId, activeBookings.Count);
        var reloaded = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken) ?? entity;
        return MapToDto(reloaded, currentUserId);
    }

    public async Task<EventDto> CompleteAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        EnsureOwnershipOrAdmin(entity, currentUserId, isAdmin);

        if (entity.Status != EventStatus.Published)
        {
            throw new BadRequestException($"Only Published events can be marked Completed. Current status: {entity.Status}.");
        }

        entity.Status = EventStatus.Completed;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        unitOfWork.Events.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(entity, currentUserId);
    }

    public async Task<int> SendRemindersAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        EnsureOwnershipOrAdmin(entity, currentUserId, isAdmin);

        if (entity.Status != EventStatus.Published)
        {
            throw new BadRequestException("Reminders can only be sent for Published events.");
        }

        var activeBookings = await unitOfWork.Events.GetActiveBookingsWithUserAsync(eventId, cancellationToken);
        var confirmedBookings = activeBookings.Where(b => b.Status == BookingStatus.Confirmed).ToList();

        foreach (var booking in confirmedBookings)
        {
            if (!string.IsNullOrWhiteSpace(booking.User?.Email))
            {
                await notificationService.SendAsync(
                    booking.UserId,
                    booking.User.Email,
                    NotificationType.EventReminder,
                    $"Reminder: {entity.Title}",
                    $"Reminder: '{entity.Title}' starts on {entity.StartDateUtc:dd MMM yyyy HH:mm} UTC at {entity.Location}. Booking Ref: {booking.BookingReference}.",
                    entity.Id,
                    cancellationToken);
            }
        }

        return confirmedBookings.Count;
    }

    private static void EnsureOwnershipOrAdmin(Event entity, string currentUserId, bool isAdmin)
    {
        if (!isAdmin && entity.OrganiserId != currentUserId)
        {
            throw new ForbiddenException("You can only modify events that you created.");
        }
    }

    private static EventDto MapToDto(Event entity, string currentUserId)
    {
        var confirmedCount = entity.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        var waitlistCount = entity.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);
        var availableSeats = Math.Max(0, entity.Capacity - confirmedCount);
        var userBooking = entity.Bookings.FirstOrDefault(b => b.UserId == currentUserId);

        return new EventDto(
            entity.Id,
            entity.Title,
            entity.Description,
            entity.Location,
            entity.IsVirtual,
            entity.StartDateUtc,
            entity.EndDateUtc,
            entity.Capacity,
            confirmedCount,
            waitlistCount,
            availableSeats,
            entity.Status,
            entity.CategoryId,
            entity.Category?.Name ?? string.Empty,
            entity.Category?.Slug ?? string.Empty,
            entity.OrganiserId,
            entity.Organiser?.FullName ?? string.Empty,
            userBooking?.Status,
            userBooking?.Id,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);
    }
}
