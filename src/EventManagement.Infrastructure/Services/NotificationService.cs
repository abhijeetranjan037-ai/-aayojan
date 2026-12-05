using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Services;

/// <summary>
/// Persists in-app notification records and logs email stub dispatches.
/// </summary>
public sealed class NotificationService(
    IUnitOfWork unitOfWork,
    AppDbContext dbContext,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task SendAsync(
        string userId,
        string recipientEmail,
        NotificationType type,
        string subject,
        string message,
        int? eventId = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var notification = new Notification
        {
            UserId = userId,
            EventId = eventId,
            Type = type,
            Subject = subject,
            Message = message,
            IsSent = true,
            SentAtUtc = now,
            CreatedAtUtc = now
        };

        await unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "[EMAIL STUB] To: {Email} | Type: {Type} | Subject: {Subject} | Body: {Message}",
            recipientEmail,
            type,
            subject,
            message);
    }

    public Task SendPasswordResetAsync(
        string userId,
        string recipientEmail,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        var subject = "Aayojan - Password Reset Request";
        var message = $"Use this password reset token to reset your password: {resetToken}";

        return SendAsync(
            userId,
            recipientEmail,
            NotificationType.PasswordReset,
            subject,
            message,
            eventId: null,
            cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync(
        string userId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly)
        {
            q = q.Where(n => !n.IsRead);
        }

        return await q
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(50)
            .Select(n => new NotificationDto(
                n.Id,
                n.EventId,
                n.Type,
                n.Subject,
                n.Message,
                n.IsSent,
                n.SentAtUtc,
                n.IsRead,
                n.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task MarkAsReadAsync(
        int notificationId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var notification = await unitOfWork.Notifications.GetByIdAsync(notificationId, cancellationToken)
            ?? throw new NotFoundException("Notification not found.");

        if (notification.UserId != userId)
        {
            throw new ForbiddenException("You cannot modify another user's notification.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.UpdatedAtUtc = DateTime.UtcNow;
            unitOfWork.Notifications.Update(notification);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
