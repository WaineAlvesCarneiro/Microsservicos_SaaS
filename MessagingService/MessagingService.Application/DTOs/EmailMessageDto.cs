using System.Text.Json;

namespace MessagingService.Application.DTOs;

public sealed class EmailMessageDto
{
    public Guid? MessageId { get; init; }
    public string? Para { get; init; }
    public string? Assunto { get; init; }
    public string? Corpo { get; init; }
    public long TenancyId { get; init; }
    public string? EventType { get; init; }
    public Dictionary<string, JsonElement>? Payload { get; init; }
    public string? TipoNotificacao { get; init; }
    public string? Nome { get; init; }
    public string? SenhaTemporaria { get; init; }
    public string? Link { get; init; }
}
