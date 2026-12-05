using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
public sealed class BookingsController(
    IBookingService bookingService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BookEvent(
        [FromBody] CreateBookingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var booking = await bookingService.BookEventAsync(request.EventId, userId, cancellationToken);
        var message = booking.Status == BookingStatus.Confirmed
            ? "Booking confirmed."
            : $"Event is full. Added to waitlist at position #{booking.WaitlistPosition}.";

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, ApiResponse<BookingDto>.Ok(booking, message));
    }

    [HttpGet("my")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BookingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyBookings(
        [FromQuery] BookingStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var bookings = await bookingService.GetMyBookingsAsync(userId, status, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<BookingDto>>.Ok(bookings));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var booking = await bookingService.GetByIdAsync(id, userId, currentUser.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse<BookingDto>.Ok(booking));
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(
        int id,
        [FromBody] CancelBookingRequestDto? request = null,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var cancelled = await bookingService.CancelBookingAsync(
            id,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            request?.Reason,
            cancellationToken);

        return Ok(ApiResponse<BookingDto>.Ok(cancelled, "Booking cancelled."));
    }

    [HttpPatch("{id:int}/attendance")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAttendance(
        int id,
        [FromBody] MarkAttendanceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await bookingService.MarkAttendanceAsync(
            id,
            request.Attended,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse<BookingDto>.Ok(updated, "Attendance updated."));
    }
}
