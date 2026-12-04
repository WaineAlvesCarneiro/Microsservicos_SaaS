using System.Net;
using System.Net.Mail;
using MessagingService.Application.Interfaces;
using MessagingService.Domain.Entities;
using MessagingService.Domain.Enums;
using MessagingService.Infrastructure.Email.Templates;

namespace MessagingService.Infrastructure.Email;

public sealed class SmtpEmailSender(ITenancySmtpSettingsProvider smtpSettingsProvider) : IEmailSender
{

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = await smtpSettingsProvider.GetAsync(message.TenancyId, cancellationToken)
            ?? throw new InvalidOperationException("SMTP settings are not configured for this Tenancy.");
        var (subject, htmlBody) = Render(message);

        using var mail = new MailMessage
        {
            From = string.IsNullOrWhiteSpace(message.SenderName)
                ? new MailAddress(settings.Email)
                : new MailAddress(settings.Email, message.SenderName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8
        };
        mail.To.Add(new MailAddress(message.Recipient));

        using var client = new SmtpClient(settings.SmtpHost, settings.SmtpPort)
        {
            EnableSsl = settings.SmtpEnableSsl,
            UseDefaultCredentials = false,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Credentials = new NetworkCredential(settings.Email, settings.SmtpPassword)
        };

        await client.SendMailAsync(mail, cancellationToken);
    }

    private static (string Subject, string HtmlBody) Render(EmailMessage message)
    {
        return message.Type switch
        {
            NotificationType.PrimeiroAcesso => PrimeiroAcesso.Render(
                message.RecipientName!, message.TemporaryPassword!),
            NotificationType.RecuperacaoSenha => RecuperacaoSenha.Render(
                message.RecipientName!, message.ActionUrl!),
            NotificationType.NovoUsuario => NovoUsuario.Render(message.RecipientName!),
            NotificationType.TenancyCriada => TenancyCriada.Render(message.RecipientName!),
            NotificationType.TenancyAtualizada => TenancyAtualizada.Render(message.RecipientName!),
            NotificationType.UsuarioAtualizado => UsuarioAtualizado.Render(message.RecipientName!),
            NotificationType.LegacyHtml => (message.Subject, message.Body),
            _ => throw new InvalidDataException("Tipo de notificação não suportado.")
        };
    }
}
