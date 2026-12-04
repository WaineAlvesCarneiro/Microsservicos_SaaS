using MessagingService.Application.Models;

namespace MessagingService.Application.Interfaces;

public interface ITenancySmtpSettingsProvider
{
    Task<TenancySmtpSettings?> GetAsync(long tenancyId, CancellationToken cancellationToken = default);
}
