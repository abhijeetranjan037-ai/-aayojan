using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventManagement.UnitTests.Services;

public sealed class BookingServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IEventRepository> _eventRepoMock = new();
    private readonly Mock<IBookingRepository> _bookingRepoMock = new();
    private readonly Mock<INotificationService> _notificationMock = new();
    private readonly Mock<IUserLookupService> _userLookupMock = new();
    private readonly Mock<ILogger<BookingService>> _loggerMock = new();
    private readonly BookingService _sut;

    public BookingServiceTests()
    {
        _uowMock.Setup(u => u.Events).Returns(_eventRepoMock.Object);
        _uowMock.Setup(u => u.Bookings).Returns(_bookingRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _uowMock.Setup(u => u.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task>>(),
                It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((fn, ct) => fn(ct));

        _sut = new BookingService(
            _uowMock.Object,
            _notificationMock.Object,
            _userLookupMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task BookEventAsync_WhenCapacityAvailable_CreatesConfirmedBookingAndNotifies()
    {
        var user = new BasicUserInfo("u1", "u1@xyzevents.com", "Rahul", true);
        var ev = CreatePublishedEvent(1, capacity: 10);

        _userLookupMock.Setup(u => u.GetByIdAsync("u1", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookingRepoMock.Setup(b => b.GetUserEventBookingAsync("u1", 1, It.IsAny<CancellationToken>())).ReturnsAsync((Booking?)null);
        _bookingRepoMock.Setup(b => b.GetConfirmedCountAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(3);
        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((Booking?)null);

        var result = await _sut.BookEventAsync(1, "u1");

        result.Status.Should().Be(BookingStatus.Confirmed);
        result.WaitlistPosition.Should().BeNull();
        result.BookingReference.Should().StartWith("AYJ-");
        _bookingRepoMock.Verify(b => b.AddAsync(It.Is<Booking>(bk => bk.Status == BookingStatus.Confirmed), It.IsAny<CancellationToken>()), Times.Once);
        _notificationMock.Verify(n => n.SendAsync(
            "u1", "u1@xyzevents.com", NotificationType.BookingConfirmation,
            It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BookEventAsync_WhenAtFullCapacity_AddsToWaitlistWithNextPosition()
    {
        var user = new BasicUserInfo("u2", "u2@xyzevents.com", "Sneha", true);
        var ev = CreatePublishedEvent(1, capacity: 5);

        _userLookupMock.Setup(u => u.GetByIdAsync("u2", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookingRepoMock.Setup(b => b.GetUserEventBookingAsync("u2", 1, It.IsAny<CancellationToken>())).ReturnsAsync((Booking?)null);
        _bookingRepoMock.Setup(b => b.GetConfirmedCountAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(5);
        _bookingRepoMock.Setup(b => b.GetMaxWaitlistPositionAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(2);
        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((Booking?)null);

        var result = await _sut.BookEventAsync(1, "u2");

        result.Status.Should().Be(BookingStatus.Waitlisted);
        result.WaitlistPosition.Should().Be(3);
        _notificationMock.Verify(n => n.SendAsync(
            "u2", "u2@xyzevents.com", NotificationType.WaitlistAdded,
            It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BookEventAsync_WhenDuplicateActiveBookingExists_ThrowsConflictException()
    {
        var user = new BasicUserInfo("u1", "u1@xyzevents.com", "Rahul", true);
        var ev = CreatePublishedEvent(1, capacity: 10);
        var existing = new Booking { Id = 99, EventId = 1, UserId = "u1", Status = BookingStatus.Confirmed };

        _userLookupMock.Setup(u => u.GetByIdAsync("u1", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookingRepoMock.Setup(b => b.GetUserEventBookingAsync("u1", 1, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var act = () => _sut.BookEventAsync(1, "u1");

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task BookEventAsync_WhenPreviouslyCancelled_ReactivatesBooking()
    {
        var user = new BasicUserInfo("u1", "u1@xyzevents.com", "Rahul", true);
        var ev = CreatePublishedEvent(1, capacity: 10);
        var cancelledBooking = new Booking
        {
            Id = 55,
            EventId = 1,
            UserId = "u1",
            BookingReference = "AYJ-2026-OLD001",
            Status = BookingStatus.Cancelled,
            CancelledAtUtc = DateTime.UtcNow.AddDays(-1)
        };

        _userLookupMock.Setup(u => u.GetByIdAsync("u1", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookingRepoMock.Setup(b => b.GetUserEventBookingAsync("u1", 1, It.IsAny<CancellationToken>())).ReturnsAsync(cancelledBooking);
        _bookingRepoMock.Setup(b => b.GetConfirmedCountAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(55, It.IsAny<CancellationToken>())).ReturnsAsync((Booking?)null);

        var result = await _sut.BookEventAsync(1, "u1");

        result.Id.Should().Be(55);
        result.Status.Should().Be(BookingStatus.Confirmed);
        result.CancelledAtUtc.Should().BeNull();
        _bookingRepoMock.Verify(b => b.Update(cancelledBooking), Times.Once);
        _bookingRepoMock.Verify(b => b.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task BookEventAsync_WhenEventIsDraft_ThrowsBadRequestException()
    {
        var user = new BasicUserInfo("u1", "u1@xyzevents.com", "Rahul", true);
        var ev = CreatePublishedEvent(1, capacity: 10);
        ev.Status = EventStatus.Draft;

        _userLookupMock.Setup(u => u.GetByIdAsync("u1", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _eventRepoMock.Setup(e => e.GetByIdWithDetailsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var act = () => _sut.BookEventAsync(1, "u1");

        await act.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task CancelBookingAsync_WhenConfirmedCancelled_PromotesFirstWaitlistedAndReindexesRemaining()
    {
        var ev = CreatePublishedEvent(1, capacity: 2);
        var confirmedBooking = new Booking
        {
            Id = 10,
            EventId = 1,
            Event = ev,
            UserId = "u1",
            User = new ApplicationUser { Id = "u1", Email = "u1@xyzevents.com", FullName = "User One" },
            BookingReference = "AYJ-2026-0001",
            Status = BookingStatus.Confirmed
        };
        var waitlistedFirst = new Booking
        {
            Id = 11,
            EventId = 1,
            Event = ev,
            UserId = "u2",
            User = new ApplicationUser { Id = "u2", Email = "u2@xyzevents.com", FullName = "User Two" },
            BookingReference = "AYJ-2026-0002",
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = 1
        };
        var waitlistedSecond = new Booking
        {
            Id = 12,
            EventId = 1,
            Event = ev,
            UserId = "u3",
            BookingReference = "AYJ-2026-0003",
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = 2
        };

        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(confirmedBooking);
        _bookingRepoMock.Setup(b => b.GetConfirmedCountAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(2);
        _bookingRepoMock.Setup(b => b.GetNextWaitlistedAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(waitlistedFirst);
        _bookingRepoMock.Setup(b => b.GetWaitlistedOrderedAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync([waitlistedSecond]);

        var result = await _sut.CancelBookingAsync(10, "u1", isAdmin: false, reason: "Schedule conflict");

        result.Status.Should().Be(BookingStatus.Cancelled);
        waitlistedFirst.Status.Should().Be(BookingStatus.Confirmed);
        waitlistedFirst.WaitlistPosition.Should().BeNull();
        waitlistedFirst.PromotedAtUtc.Should().NotBeNull();
        waitlistedSecond.WaitlistPosition.Should().Be(1);

        _notificationMock.Verify(n => n.SendAsync(
            "u1", "u1@xyzevents.com", NotificationType.BookingCancelled,
            It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()), Times.Once);

        _notificationMock.Verify(n => n.SendAsync(
            "u2", "u2@xyzevents.com", NotificationType.WaitlistPromoted,
            It.IsAny<string>(), It.IsAny<string>(), 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CancelBookingAsync_WhenWaitlistedCancelled_DoesNotPromoteAndCompactsRemaining()
    {
        var ev = CreatePublishedEvent(1, capacity: 1);
        var waitlistedFirst = new Booking
        {
            Id = 11,
            EventId = 1,
            Event = ev,
            UserId = "u2",
            User = new ApplicationUser { Id = "u2", Email = "u2@xyzevents.com", FullName = "User Two" },
            BookingReference = "AYJ-2026-0002",
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = 1
        };
        var waitlistedSecond = new Booking
        {
            Id = 12,
            EventId = 1,
            Event = ev,
            UserId = "u3",
            BookingReference = "AYJ-2026-0003",
            Status = BookingStatus.Waitlisted,
            WaitlistPosition = 2
        };

        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(11, It.IsAny<CancellationToken>())).ReturnsAsync(waitlistedFirst);
        _bookingRepoMock.Setup(b => b.GetWaitlistedOrderedAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync([waitlistedSecond]);

        var result = await _sut.CancelBookingAsync(11, "u2", isAdmin: false);

        result.Status.Should().Be(BookingStatus.Cancelled);
        waitlistedSecond.WaitlistPosition.Should().Be(1);
        _bookingRepoMock.Verify(b => b.GetNextWaitlistedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelBookingAsync_WhenUnauthorizedUser_ThrowsForbiddenException()
    {
        var ev = CreatePublishedEvent(1, capacity: 10);
        var booking = new Booking
        {
            Id = 10,
            EventId = 1,
            Event = ev,
            UserId = "u1",
            Status = BookingStatus.Confirmed
        };

        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var act = () => _sut.CancelBookingAsync(10, "intruder-user", isAdmin: false);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task MarkAttendanceAsync_WhenConfirmed_UpdatesAttendedFlag()
    {
        var ev = CreatePublishedEvent(1, capacity: 10);
        var booking = new Booking
        {
            Id = 10,
            EventId = 1,
            Event = ev,
            UserId = "u1",
            User = new ApplicationUser { Id = "u1", Email = "u1@xyzevents.com", FullName = "Rahul" },
            BookingReference = "AYJ-2026-0001",
            Status = BookingStatus.Confirmed,
            Attended = false
        };

        _bookingRepoMock.Setup(b => b.GetByIdWithDetailsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await _sut.MarkAttendanceAsync(10, true, "org-1", isAdmin: false);

        result.Attended.Should().BeTrue();
        _bookingRepoMock.Verify(b => b.Update(booking), Times.Once);
    }

    private static Event CreatePublishedEvent(int id, int capacity) => new()
    {
        Id = id,
        Title = "Cloud Summit",
        Location = "Bengaluru",
        IsVirtual = false,
        StartDateUtc = DateTime.UtcNow.AddDays(5),
        EndDateUtc = DateTime.UtcNow.AddDays(5).AddHours(4),
        Capacity = capacity,
        Status = EventStatus.Published,
        OrganiserId = "org-1"
    };
}
