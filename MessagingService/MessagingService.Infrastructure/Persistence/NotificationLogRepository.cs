using MessagingService.Application.Interfaces;
using MessagingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MessagingService.Infrastructure.Persistence;

public sealed class NotificationLogRepository(MessagingDbContext context) : INotificationLogRepository
{
    private readonly MessagingDbContext _context = context;

    public Task<NotificationLog?> GetByMessageIdAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        return _context.NotificationLogs
            .SingleOrDefaultAsync(log => log.MessageId == messageId, cancellationToken);
    }

    public async Task AddAsync(NotificationLog notificationLog, CancellationToken cancellationToken = default)
    {
        await _context.NotificationLogs.AddAsync(notificationLog, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(NotificationLog notificationLog, CancellationToken cancellationToken = default)
    {
        _context.NotificationLogs.Update(notificationLog);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
