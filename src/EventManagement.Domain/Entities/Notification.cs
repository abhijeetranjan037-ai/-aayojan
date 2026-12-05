using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Notification : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int? EventId { get; set; }
    public Event? Event { get; set; }

    public NotificationType Type { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsSent { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public bool IsRead { get; set; }
}
