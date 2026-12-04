using MessagingService.Application.DTOs;
using MessagingService.Application.Interfaces;
using MessagingService.Domain.Entities;
using MessagingService.Domain.Enums;

namespace MessagingService.Application.UseCases.SendEmail;

public sealed class SendEmailHandler(
    SendEmailValidator validator,
    IEmailSender emailSender,
    INotificationLogRepository notificationLogRepository)
{
    public async Task HandleAsync(SendEmailCommand command, CancellationToken cancellationToken = default)
    {
        var validationError = validator.Validate(command.Message);
        if (validationError is not null)
            throw new InvalidDataException(validationError);

        var message = Map(command.Message);
        var log = await notificationLogRepository.GetByMessageIdAsync(message.MessageId, cancellationToken);

        if (log?.Status == MessageStatus.Sent)
            return;

        if (log is null)
        {
            log = new NotificationLog
            {
                Id = Guid.NewGuid(),
                MessageId = message.MessageId,
                TenancyId = message.TenancyId,
                Type = message.Type,
                Status = MessageStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow
            };
            await notificationLogRepository.AddAsync(log, cancellationToken);
        }
        else
        {
            log.TenancyId = message.TenancyId;
            log.Type = message.Type;
            log.MarkPending(DateTime.UtcNow);
            await notificationLogRepository.UpdateAsync(log, cancellationToken);
        }

        try
        {
            await emailSender.SendAsync(message, cancellationToken);
            log.MarkSent(DateTime.UtcNow);
            await notificationLogRepository.UpdateAsync(log, cancellationToken);
        }
        catch (Exception exception)
        {
            var failureCode = exception.GetType().Name;
            log.MarkFailed(failureCode[..Math.Min(failureCode.Length, 100)], DateTime.UtcNow);
            await notificationLogRepository.UpdateAsync(log, cancellationToken);
            throw;
        }
    }

    private static EmailMessage Map(EmailMessageDto dto)
    {
        var messageId = dto.MessageId.GetValueOrDefault();
        if (messageId == Guid.Empty)
            messageId = Guid.NewGuid();

        var eventType = string.IsNullOrWhiteSpace(dto.EventType)
            ? dto.TipoNotificacao
            : dto.EventType;
        var type = string.IsNullOrWhiteSpace(eventType)
            ? NotificationType.LegacyHtml
            : Enum.Parse<NotificationType>(eventType, ignoreCase: true);

        return new EmailMessage
        {
            MessageId = messageId,
            Recipient = dto.Para!.Trim(),
            Subject = dto.Assunto?.Trim() ?? string.Empty,
            Body = dto.Corpo ?? string.Empty,
            TenancyId = dto.TenancyId,
            Type = type,
            SenderName = PayloadValue(dto, "nomeRemetente", null)?.Trim(),
            RecipientName = PayloadValue(dto, "nome", dto.Nome)?.Trim(),
            TemporaryPassword = PayloadValue(dto, "senhaTemporaria", dto.SenhaTemporaria),
            ActionUrl = PayloadValue(dto, "link", dto.Link)
        };
    }

    private static string? PayloadValue(EmailMessageDto dto, string key, string? legacyValue)
    {
        if (dto.Payload is null || !dto.Payload.TryGetValue(key, out var value))
            return legacyValue;

        return value.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => value.GetString(),
            System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined => null,
            _ => value.ToString()
        };
    }
}
