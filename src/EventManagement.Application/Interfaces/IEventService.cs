using EventManagement.Application.Common.Models;
using EventManagement.Application.DTOs.Events;

namespace EventManagement.Application.Interfaces;

public interface IEventService
{
    Task<PagedResult<EventDto>> GetEventsAsync(
        EventQueryDto query,
        string currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default);

    Task<PagedResult<EventDto>> GetMyEventsAsync(
        EventQueryDto query,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> GetByIdAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        bool isOrganiser,
        CancellationToken cancellationToken = default);

    Task<EventDto> CreateAsync(
        CreateEventRequestDto request,
        string organiserId,
        CancellationToken cancellationToken = default);

    Task<EventDto> UpdateAsync(
        int eventId,
        UpdateEventRequestDto request,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> PublishAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> CancelAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<EventDto> CompleteAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<int> SendRemindersAsync(
        int eventId,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
