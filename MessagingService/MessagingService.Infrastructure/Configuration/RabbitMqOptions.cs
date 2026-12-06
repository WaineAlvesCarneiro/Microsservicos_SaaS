using System.ComponentModel.DataAnnotations;
using MessagingService.Domain.Constants;

namespace MessagingService.Infrastructure.Configuration;

public sealed class RabbitMqOptions
{
    [Required]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    [Required]
    public string UserName { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string QueueName { get; init; } = MessageQueues.Email;

    [Required]
    public string DeadLetterExchange { get; init; } = "email.exchange";

    [Required]
    public string DeadLetterQueue { get; init; } = MessageQueues.EmailError;

    [Range(1, 1000)]
    public ushort PrefetchCount { get; init; } = 1;
}
