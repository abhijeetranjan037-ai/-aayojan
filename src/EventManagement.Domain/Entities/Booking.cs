using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Booking : BaseEntity
{
    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public int? WaitlistPosition { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public DateTime BookedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PromotedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public bool Attended { get; set; }
}
