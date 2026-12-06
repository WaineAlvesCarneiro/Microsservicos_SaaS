using MessagingService.Domain.Enums;

namespace MessagingService.Domain.Entities;

public sealed class NotificationLog
{
    public Guid Id { get; set; }
    public Guid MessageId { get; set; }
    public long? TenancyId { get; set; }
    public NotificationType Type { get; set; }
    public MessageStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? FailureCode { get; set; }

    public void MarkSent(DateTime utcNow)
    {
        Status = MessageStatus.Sent;
        CompletedAtUtc = utcNow;
        FailureCode = null;
    }

    public void MarkFailed(string failureCode, DateTime utcNow)
    {
        Status = MessageStatus.Failed;
        CompletedAtUtc = utcNow;
        FailureCode = failureCode;
    }

    public void MarkPending(DateTime utcNow)
    {
        Status = MessageStatus.Pending;
        CreatedAtUtc = utcNow;
        CompletedAtUtc = null;
        FailureCode = null;
    }
}
