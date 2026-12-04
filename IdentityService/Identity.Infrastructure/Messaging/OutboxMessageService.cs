using System.Text.Json;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;

namespace Identity.Infrastructure.Messaging;

public sealed class OutboxMessageService(
    ApplicationDbContext context,
    IOutboxPayloadProtector payloadProtector) : IMensageriaService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public Task PublicarMensagemAsync<T>(T mensagem) where T : class =>
        PublicarMensagemAsync(mensagem, null, CancellationToken.None);

    public async Task PublicarMensagemAsync<T>(T mensagem, Tenancy? tenancy, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(mensagem);

        var outboxMessage = new OutboxMessage
        {
            MessageType = typeof(T).Name,
            Payload = payloadProtector.Protect(JsonSerializer.Serialize(mensagem, JsonOptions)),
            Tenancy = tenancy
        };

        await context.OutboxMessages.AddAsync(outboxMessage, cancellationToken);
    }
}
