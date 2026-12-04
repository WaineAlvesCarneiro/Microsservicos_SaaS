using MessagingService.Domain.Entities;

namespace MessagingService.Application.Interfaces;

public interface INotificationLogRepository
{
    Task<NotificationLog?> GetByMessageIdAsync(Guid messageId, CancellationToken cancellationToken = default);
    Task AddAsync(NotificationLog notificationLog, CancellationToken cancellationToken = default);
    Task UpdateAsync(NotificationLog notificationLog, CancellationToken cancellationToken = default);
}
