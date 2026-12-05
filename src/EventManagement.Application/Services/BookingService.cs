using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace EventManagement.Application.Services;

public sealed class BookingService(
    IUnitOfWork unitOfWork,
    INotificationService notificationService,
    IUserLookupService userLookupService,
    ILogger<BookingService> logger) : IBookingService
{
    public async Task<BookingDto> BookEventAsync(
        int eventId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userLookupService.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User account not found.");

        if (!user.IsActive)
        {
            throw new ForbiddenException("Inactive users cannot create bookings.");
        }

        Booking createdOrUpdated = null!;
        Event eventEntity = null!;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            eventEntity = await unitOfWork.Events.GetByIdWithDetailsAsync(eventId, ct)
                ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

            if (eventEntity.Status != EventStatus.Published)
            {
                throw new BadRequestException($"Cannot book an event with status '{eventEntity.Status}'.");
            }

            if (eventEntity.EndDateUtc <= DateTime.UtcNow)
            {
                throw new BadRequestException("Cannot book an event that has already ended.");
            }

            var existingBooking = await unitOfWork.Bookings.GetUserEventBookingAsync(userId, eventId, ct);
            if (existingBooking is not null && existingBooking.Status is BookingStatus.Confirmed or BookingStatus.Waitlisted)
            {
                throw new ConflictException($"You already have a {existingBooking.Status} booking for this event.");
            }

            var confirmedCount = await unitOfWork.Bookings.GetConfirmedCountAsync(eventId, ct);
            var now = DateTime.UtcNow;
            var isConfirmed = confirmedCount < eventEntity.Capacity;
            int? waitlistPosition = null;

            if (!isConfirmed)
            {
                var maxPos = await unitOfWork.Bookings.GetMaxWaitlistPositionAsync(eventId, ct);
                waitlistPosition = maxPos + 1;
            }

            if (existingBooking is not null)
            {
                // Reactivate previously cancelled booking to respect the unique (UserId, EventId) constraint.
                existingBooking.Status = isConfirmed ? BookingStatus.Confirmed : BookingStatus.Waitlisted;
                existingBooking.WaitlistPosition = waitlistPosition;
                existingBooking.BookedAtUtc = now;
                existingBooking.CancelledAtUtc = null;
                existingBooking.CancellationReason = null;
                existingBooking.PromotedAtUtc = null;
                existingBooking.Attended = false;
                existingBooking.UpdatedAtUtc = now;

                unitOfWork.Bookings.Update(existingBooking);
                createdOrUpdated = existingBooking;
            }
            else
            {
                createdOrUpdated = new Booking
                {
                    EventId = eventId,
                    UserId = userId,
                    Status = isConfirmed ? BookingStatus.Confirmed : BookingStatus.Waitlisted,
                    WaitlistPosition = waitlistPosition,
                    BookingReference = GenerateBookingReference(),
                    BookedAtUtc = now,
                    CreatedAtUtc = now
                };

                await unitOfWork.Bookings.AddAsync(createdOrUpdated, ct);
            }

            await unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        if (createdOrUpdated.Status == BookingStatus.Confirmed)
        {
            await notificationService.SendAsync(
                userId,
                user.Email,
                NotificationType.BookingConfirmation,
                $"Booking Confirmed: {eventEntity.Title}",
                $"Your seat is confirmed for '{eventEntity.Title}' on {eventEntity.StartDateUtc:dd MMM yyyy HH:mm} UTC. Reference: {createdOrUpdated.BookingReference}.",
                eventEntity.Id,
                cancellationToken);
        }
        else
        {
            await notificationService.SendAsync(
                userId,
                user.Email,
                NotificationType.WaitlistAdded,
                $"Waitlist Joined: {eventEntity.Title}",
                $"'{eventEntity.Title}' is currently full. You are #{createdOrUpdated.WaitlistPosition} on the waitlist (Ref: {createdOrUpdated.BookingReference}).",
                eventEntity.Id,
                cancellationToken);
        }

        logger.LogInformation(
            "User {UserId} booked Event {EventId} -> {Status} (Ref {Reference})",
            userId,
            eventId,
            createdOrUpdated.Status,
            createdOrUpdated.BookingReference);

        var loaded = await unitOfWork.Bookings.GetByIdWithDetailsAsync(createdOrUpdated.Id, cancellationToken);
        return loaded is not null
            ? MapToDto(loaded)
            : MapToDto(createdOrUpdated, eventEntity, user);
    }

    public async Task<BookingDto> CancelBookingAsync(
        int bookingId,
        string currentUserId,
        bool isAdmin,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        Booking booking = null!;
        Booking? promotedBooking = null;
        string? participantEmail = null;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            booking = await unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, ct)
                ?? throw new NotFoundException($"Booking with ID {bookingId} was not found.");

            var isBookingOwner = booking.UserId == currentUserId;
            var isEventOrganiser = booking.Event.OrganiserId == currentUserId;
            if (!isAdmin && !isBookingOwner && !isEventOrganiser)
            {
                throw new ForbiddenException("You do not have permission to cancel this booking.");
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                throw new BadRequestException("This booking is already cancelled.");
            }

            if (booking.Event.Status == EventStatus.Completed)
            {
                throw new BadRequestException("Cannot cancel a booking for a completed event.");
            }

            participantEmail = booking.User?.Email;
            var wasConfirmed = booking.Status == BookingStatus.Confirmed;
            var now = DateTime.UtcNow;

            booking.Status = BookingStatus.Cancelled;
            booking.WaitlistPosition = null;
            booking.CancelledAtUtc = now;
            booking.CancellationReason = string.IsNullOrWhiteSpace(reason) ? "Cancelled by user." : reason.Trim();
            booking.UpdatedAtUtc = now;
            unitOfWork.Bookings.Update(booking);

            if (wasConfirmed && booking.Event.Status == EventStatus.Published)
            {
                var confirmedAfterCancel = await unitOfWork.Bookings.GetConfirmedCountAsync(booking.EventId, ct) - 1;
                if (confirmedAfterCancel < booking.Event.Capacity)
                {
                    var nextWaitlisted = await unitOfWork.Bookings.GetNextWaitlistedAsync(booking.EventId, ct);
                    if (nextWaitlisted is not null)
                    {
                        nextWaitlisted.Status = BookingStatus.Confirmed;
                        nextWaitlisted.WaitlistPosition = null;
                        nextWaitlisted.PromotedAtUtc = now;
                        nextWaitlisted.UpdatedAtUtc = now;
                        unitOfWork.Bookings.Update(nextWaitlisted);
                        promotedBooking = nextWaitlisted;
                    }
                }
            }

            await unitOfWork.SaveChangesAsync(ct);

            // Re-compact remaining waitlist positions cleanly (1, 2, 3...).
            var remainingWaitlist = await unitOfWork.Bookings.GetWaitlistedOrderedAsync(booking.EventId, ct);
            var pos = 1;
            var changed = false;
            foreach (var item in remainingWaitlist)
            {
                if (item.WaitlistPosition != pos)
                {
                    item.WaitlistPosition = pos;
                    item.UpdatedAtUtc = now;
                    unitOfWork.Bookings.Update(item);
                    changed = true;
                }
                pos++;
            }

            if (changed)
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
        }, cancellationToken);

        if (string.IsNullOrWhiteSpace(participantEmail))
        {
            participantEmail = (await userLookupService.GetByIdAsync(booking.UserId, cancellationToken))?.Email;
        }

        if (!string.IsNullOrWhiteSpace(participantEmail))
        {
            await notificationService.SendAsync(
                booking.UserId,
                participantEmail,
                NotificationType.BookingCancelled,
                $"Booking Cancelled: {booking.Event.Title}",
                $"Your booking ({booking.BookingReference}) for '{booking.Event.Title}' has been cancelled.",
                booking.EventId,
                cancellationToken);
        }

        if (promotedBooking is not null)
        {
            var promotedEmail = promotedBooking.User?.Email
                ?? (await userLookupService.GetByIdAsync(promotedBooking.UserId, cancellationToken))?.Email;

            if (!string.IsNullOrWhiteSpace(promotedEmail))
            {
                await notificationService.SendAsync(
                    promotedBooking.UserId,
                    promotedEmail,
                    NotificationType.WaitlistPromoted,
                    $"Seat Confirmed (Promoted from Waitlist): {booking.Event.Title}",
                    $"Good news! A seat opened up for '{booking.Event.Title}' and your booking ({promotedBooking.BookingReference}) is now Confirmed.",
                    booking.EventId,
                    cancellationToken);
            }

            logger.LogInformation(
                "Auto-promoted waitlisted booking {PromotedBookingId} for user {PromotedUserId} on event {EventId}",
                promotedBooking.Id,
                promotedBooking.UserId,
                booking.EventId);
        }

        return MapToDto(booking);
    }

    public async Task<PagedResult<BookingDto>> GetMyBookingsAsync(
        string userId,
        BookingStatus? status = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await unitOfWork.Bookings.GetUserBookingsPagedAsync(
            userId,
            status,
            normalizedPage,
            normalizedSize,
            cancellationToken);

        return new PagedResult<BookingDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Page = normalizedPage,
            PageSize = normalizedSize,
            TotalCount = totalCount
        };
    }

    public async Task<BookingDto> GetByIdAsync(
        int bookingId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking with ID {bookingId} was not found.");

        if (!isAdmin && booking.UserId != currentUserId && booking.Event.OrganiserId != currentUserId)
        {
            throw new ForbiddenException("You do not have permission to view this booking.");
        }

        return MapToDto(booking);
    }

    public async Task<PagedResult<BookingDto>> GetEventBookingsAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        BookingStatus? status = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var eventEntity = await unitOfWork.Events.GetByIdAsync(eventId, cancellationToken)
            ?? throw new NotFoundException($"Event with ID {eventId} was not found.");

        if (!isAdmin && eventEntity.OrganiserId != currentUserId)
        {
            throw new ForbiddenException("You can only view bookings for events you organise.");
        }

        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 1, 100);

        var (items, totalCount) = await unitOfWork.Bookings.GetEventBookingsPagedAsync(
            eventId,
            status,
            normalizedPage,
            normalizedSize,
            cancellationToken);

        return new PagedResult<BookingDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Page = normalizedPage,
            PageSize = normalizedSize,
            TotalCount = totalCount
        };
    }

    public async Task<BookingDto> MarkAttendanceAsync(
        int bookingId,
        bool attended,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var booking = await unitOfWork.Bookings.GetByIdWithDetailsAsync(bookingId, cancellationToken)
            ?? throw new NotFoundException($"Booking with ID {bookingId} was not found.");

        if (!isAdmin && booking.Event.OrganiserId != currentUserId)
        {
            throw new ForbiddenException("You can only mark attendance for events you organise.");
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            throw new BadRequestException("Attendance can only be marked for Confirmed bookings.");
        }

        booking.Attended = attended;
        booking.UpdatedAtUtc = DateTime.UtcNow;
        unitOfWork.Bookings.Update(booking);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(booking);
    }

    private static string GenerateBookingReference()
        => $"AYJ-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static BookingDto MapToDto(Booking booking)
        => new(
            booking.Id,
            booking.BookingReference,
            booking.EventId,
            booking.Event?.Title ?? string.Empty,
            booking.Event?.Location ?? string.Empty,
            booking.Event?.IsVirtual ?? false,
            booking.Event?.StartDateUtc ?? DateTime.MinValue,
            booking.Event?.EndDateUtc ?? DateTime.MinValue,
            booking.Event?.Status ?? EventStatus.Draft,
            booking.UserId,
            booking.User?.FullName ?? string.Empty,
            booking.User?.Email ?? string.Empty,
            booking.Status,
            booking.WaitlistPosition,
            booking.Attended,
            booking.BookedAtUtc,
            booking.PromotedAtUtc,
            booking.CancelledAtUtc,
            booking.CancellationReason);

    private static BookingDto MapToDto(Booking booking, Event eventEntity, BasicUserInfo user)
        => new(
            booking.Id,
            booking.BookingReference,
            booking.EventId,
            eventEntity.Title,
            eventEntity.Location,
            eventEntity.IsVirtual,
            eventEntity.StartDateUtc,
            eventEntity.EndDateUtc,
            eventEntity.Status,
            booking.UserId,
            user.FullName,
            user.Email,
            booking.Status,
            booking.WaitlistPosition,
            booking.Attended,
            booking.BookedAtUtc,
            booking.PromotedAtUtc,
            booking.CancelledAtUtc,
            booking.CancellationReason);
}
