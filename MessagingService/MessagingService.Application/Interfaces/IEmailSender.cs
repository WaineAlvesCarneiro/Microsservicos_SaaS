using MessagingService.Domain.Entities;

namespace MessagingService.Application.Interfaces;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
