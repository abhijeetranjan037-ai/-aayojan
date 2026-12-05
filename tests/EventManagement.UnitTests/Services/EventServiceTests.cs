using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventManagement.UnitTests.Services;

public sealed class EventServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IEventRepository> _eventRepoMock = new();
    private readonly Mock<IBookingRepository> _bookingRepoMock = new();
    private readonly Mock<IRepository<EventCategory>> _categoryRepoMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<IUserLookupService> _userLookupMock = new();
    private readonly Mock<ILogger<EventService>> _loggerMock = new();
    private readonly EventService _sut;

    public EventServiceTests()
    {
        _uowMock.Setup(u => u.Events).Returns(_eventRepoMock.Object);
        _uowMock.Setup(u => u.Bookings).Returns(_bookingRepoMock.Object);
        _uowMock.Setup(u => u.Categories).Returns(_categoryRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _sut = new EventService(
            _uowMock.Object,
            _notificationMock.Object,
            _userLookupMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesDraftEvent()
    {
        var category = new EventCategory { Id = 1, Name = "Conference", Slug = "conference", IsActive = true };
        var organiser = new BasicUserInfo("org-1", "org@xyzevents.com", "Priya Sharma", true);

        _categoryRepoMock.Setup(c => c.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(category);
        _userLookupMock.Setup(u => u.GetByIdAsync("org-1", It.IsAny<CancellationToken>())).ReturnsAsync(organiser);
        _eventRepoMock.Setup(e => e.AddAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()))
            .Callback<Event, CancellationToken>((ev, _) => ev.Id = 42)
            .Returns(Task.CompletedTask);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Event?)null);

        var request = new CreateEventRequestDto(
            "Tech Summit",
            "Annual Summit",
            "Bengaluru",
            false,
            DateTime.UtcNow.AddDays(10),
            DateTime.UtcNow.AddDays(10).AddHours(6),
            100,
            1);

        var result = await _sut.CreateAsync(request, "org-1");

        result.Status.Should().Be(EventStatus.Draft);
        result.Title.Should().Be("Tech Summit");
        result.OrganiserId.Should().Be("org-1");
    }

    [Fact]
    public async Task PublishAsync_WhenDraftAndFuture_TransitionsToPublished()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Draft, capacity: 50);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var result = await _sut.PublishAsync(1, "org-1", isAdmin: false);

        result.Status.Should().Be(EventStatus.Published);
        _eventRepoMock.Verify(e => e.Update(ev), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_WhenNotDraft_ThrowsBadRequestException()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Published, capacity: 50);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var act = () => _sut.PublishAsync(1, "org-1", isAdmin: false);

        await act.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task UpdateAsync_WhenNotOwnerAndNotAdmin_ThrowsForbiddenException()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Draft, capacity: 50);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var request = new UpdateEventRequestDto(
            "Updated", "Desc", "Loc", false,
            DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(5).AddHours(2), 50, 1);

        var act = () => _sut.UpdateAsync(1, request, "other-org", isAdmin: false);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task UpdateAsync_WhenCapacityBelowConfirmedBookings_ThrowsBadRequestException()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Published, capacity: 10);
        ev.Bookings.Add(new Booking { Id = 1, EventId = 1, UserId = "u1", Status = BookingStatus.Confirmed });
        ev.Bookings.Add(new Booking { Id = 2, EventId = 1, UserId = "u2", Status = BookingStatus.Confirmed });
        ev.Bookings.Add(new Booking { Id = 3, EventId = 1, UserId = "u3", Status = BookingStatus.Confirmed });

        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var request = new UpdateEventRequestDto(
            "Summit", "Desc", "Loc", false,
            DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(5).AddHours(2), 2, 1);

        var act = () => _sut.UpdateAsync(1, request, "org-1", isAdmin: false);

        await act.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenActiveBookingsExist_ThrowsBadRequestException()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Published, capacity: 10);
        ev.Bookings.Add(new Booking { Id = 1, EventId = 1, UserId = "u1", Status = BookingStatus.Confirmed });
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var act = () => _sut.DeleteAsync(1, "org-1", isAdmin: false);

        await act.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task CancelAsync_CancelsActiveBookingsAndNotifiesParticipants()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Published, capacity: 10);
        var activeBookings = new List<Booking>
        {
            new() { Id = 10, EventId = 1, UserId = "u1", Status = BookingStatus.Confirmed, User = new ApplicationUser { Id = "u1", Email = "u1@xyzevents.com" } },
            new() { Id = 11, EventId = 1, UserId = "u2", Status = BookingStatus.Waitlisted, WaitlistPosition = 1, User = new ApplicationUser { Id = "u2", Email = "u2@xyzevents.com" } }
        };

        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _eventRepoMock.Setup(e => e.GetActiveBookingsWithUserAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(activeBookings);

        var result = await _sut.CancelAsync(1, "org-1", isAdmin: false);

        result.Status.Should().Be(EventStatus.Cancelled);
        activeBookings.Should().AllSatisfy(b => b.Status.Should().Be(BookingStatus.Cancelled));
        _notificationMock.Verify(n => n.SendAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            NotificationType.EventCancelled,
            It.IsAny<string>(),
            It.IsAny<string>(),
            1,
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetByIdAsync_WhenDraftAndParticipant_ThrowsForbiddenException()
    {
        var ev = CreateSampleEvent(1, "org-1", EventStatus.Draft, capacity: 10);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var act = () => _sut.GetByIdAsync(1, "participant-1", isAdmin: false, isOrganiser: false);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    private static Event CreateSampleEvent(int id, string organiserId, EventStatus status, int capacity) => new()
    {
        Id = id,
        Title = "Sample Event",
        Description = "Description",
        Location = "Mumbai",
        IsVirtual = false,
        StartDateUtc = DateTime.UtcNow.AddDays(7),
        EndDateUtc = DateTime.UtcNow.AddDays(7).AddHours(3),
        Capacity = capacity,
        Status = status,
        CategoryId = 1,
        Category = new EventCategory { Id = 1, Name = "Workshop", Slug = "workshop" },
        OrganiserId = organiserId,
        Organiser = new ApplicationUser { Id = organiserId, FullName = "Organiser User" },
        Bookings = new List<Booking>()
    };
}
