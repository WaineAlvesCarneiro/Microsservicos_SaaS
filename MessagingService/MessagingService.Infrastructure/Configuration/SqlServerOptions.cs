using System.ComponentModel.DataAnnotations;

namespace MessagingService.Infrastructure.Configuration;

public sealed class SqlServerOptions
{
    [Required]
    public string Host { get; init; } = string.Empty;

    [Required]
    public string Database { get; init; } = "Messaging_Db";

    [Required]
    public string UserName { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}
