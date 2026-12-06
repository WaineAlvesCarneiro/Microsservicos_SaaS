using MessagingService.Domain.Enums;

namespace MessagingService.Domain.Entities;

public sealed class EmailMessage
{
    public Guid MessageId { get; init; }
    public required string Recipient { get; init; }
    public required string Subject { get; init; }
    public required string Body { get; init; }
    public long TenancyId { get; init; }
    public NotificationType Type { get; init; }
    public string? SenderName { get; init; }
    public string? RecipientName { get; init; }
    public string? TemporaryPassword { get; init; }
    public string? ActionUrl { get; init; }
}
