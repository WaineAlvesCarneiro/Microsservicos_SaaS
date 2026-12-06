namespace MessagingService.Application.Models;

public sealed record TenancySmtpSettings(
    string SmtpHost,
    int SmtpPort,
    string Email,
    string SmtpPassword,
    bool SmtpEnableSsl);
