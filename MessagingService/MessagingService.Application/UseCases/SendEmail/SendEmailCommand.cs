using MessagingService.Application.DTOs;

namespace MessagingService.Application.UseCases.SendEmail;

public sealed record SendEmailCommand(EmailMessageDto Message);
