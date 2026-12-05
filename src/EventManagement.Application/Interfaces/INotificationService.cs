using EventManagement.Application.DTOs.Reports;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Interfaces;

public interface INotificationService
{
    Task SendAsync(
        string userId,
        string recipientEmail,
        NotificationType type,
        string subject,
        string message,
        int? eventId = null,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetAsync(
        string userId,
        string recipientEmail,
        string resetToken,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(
        string userId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(
        int notificationId,
        string userId,
        CancellationToken cancellationToken = default);
}
