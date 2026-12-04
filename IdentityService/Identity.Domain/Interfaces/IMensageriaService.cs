using System.Text.Json.Serialization;
using Identity.Domain.Entities;

namespace Identity.Domain.Interfaces;

public interface IMensageriaService
{
    Task PublicarMensagemAsync<T>(T mensagem) where T : class;
    Task PublicarMensagemAsync<T>(T mensagem, Tenancy? tenancy, CancellationToken cancellationToken = default) where T : class;
}

public record EnvioEmailRequest(
    string Para,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Assunto,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Corpo,
    long TenancyId)
{
    public EnvioEmailRequest(
        string para,
        long tenancyId,
        string eventType,
        Dictionary<string, object?> payload)
        : this(para, null, null, tenancyId)
    {
        EventType = eventType;
        Payload = payload;
    }

    public Guid MessageId { get; init; } = Guid.NewGuid();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? EventType { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, object?>? Payload { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TipoNotificacao { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Nome { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SenhaTemporaria { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Link { get; init; }
}
