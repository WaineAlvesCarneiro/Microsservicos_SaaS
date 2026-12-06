using System.ComponentModel.DataAnnotations;

namespace Identity.Infrastructure.Messaging.Configurations;

public class RabbitMqSettings
{
    [Required]
    public string Host { get; init; } = string.Empty;

    [Required]
    public string UserName { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string QueueName { get; init; } = "email.send";

    [Required]
    public string DeadLetterExchange { get; init; } = "email.exchange";

    [Required]
    public string DeadLetterQueue { get; init; } = "email.send_erro";

    [Range(1, 65535)]
    public int Port { get; init; } = 5672;
}
