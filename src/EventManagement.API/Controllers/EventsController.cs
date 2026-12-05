using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser},{AppRoles.Participant}")]
public sealed class EventsController(
    IEventService eventService,
    IBookingService bookingService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EventDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] EventQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var result = await eventService.GetEventsAsync(
            query,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            currentUser.IsInRole(AppRoles.Organiser),
            cancellationToken);

        return Ok(ApiResponse<PagedResult<EventDto>>.Ok(result));
    }

    [HttpGet("my")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EventDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyEvents(
        [FromQuery] EventQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var result = await eventService.GetMyEventsAsync(
            query,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse<PagedResult<EventDto>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var result = await eventService.GetByIdAsync(
            id,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            currentUser.IsInRole(AppRoles.Organiser),
            cancellationToken);

        return Ok(ApiResponse<EventDto>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEventRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var created = await eventService.CreateAsync(request, userId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<EventDto>.Ok(created, "Event created as Draft."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateEventRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await eventService.UpdateAsync(
            id,
            request,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            cancellationToken);

        return Ok(ApiResponse<EventDto>.Ok(updated, "Event updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        await eventService.DeleteAsync(id, userId, currentUser.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "Event deleted."));
    }

    [HttpPost("{id:int}/publish")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Publish(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await eventService.PublishAsync(id, userId, currentUser.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(updated, "Event published."));
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await eventService.CancelAsync(id, userId, currentUser.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(updated, "Event cancelled and participants notified."));
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<EventDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var updated = await eventService.CompleteAsync(id, userId, currentUser.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse<EventDto>.Ok(updated, "Event marked as completed."));
    }

    [HttpPost("{id:int}/reminders")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendReminders(int id, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var count = await eventService.SendRemindersAsync(id, userId, currentUser.IsInRole(AppRoles.Admin), cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { sentCount = count }, $"Sent {count} event reminder(s)."));
    }

    [HttpGet("{id:int}/bookings")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BookingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEventBookings(
        int id,
        [FromQuery] BookingStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("User is not authenticated.");
        var result = await bookingService.GetEventBookingsAsync(
            id,
            userId,
            currentUser.IsInRole(AppRoles.Admin),
            status,
            page,
            pageSize,
            cancellationToken);

        return Ok(ApiResponse<PagedResult<BookingDto>>.Ok(result));
    }
}
