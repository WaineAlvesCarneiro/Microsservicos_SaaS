using System.Net.Mail;
using MessagingService.Application.DTOs;
using MessagingService.Domain.Enums;

namespace MessagingService.Application.UseCases.SendEmail;

public sealed class SendEmailValidator
{
    public string? Validate(EmailMessageDto message)
    {
        if (message is null)
            return "A mensagem está vazia.";

        if (string.IsNullOrWhiteSpace(message.Para) || message.Para.Length > 320 || !MailAddress.TryCreate(message.Para, out _))
            return "O destinatário do e-mail é inválido.";

        if (message.TenancyId <= 0)
            return "TenancyId inválido.";

        if (message.MessageId is not Guid messageId || messageId == Guid.Empty)
            return "MessageId inválido.";

        if (message.Assunto?.Length > 200 || message.Corpo?.Length > 100_000)
            return "A mensagem excede o tamanho permitido.";

        var eventType = string.IsNullOrWhiteSpace(message.EventType)
            ? message.TipoNotificacao
            : message.EventType;

        if (string.IsNullOrWhiteSpace(eventType))
            return string.IsNullOrWhiteSpace(message.Assunto) || string.IsNullOrWhiteSpace(message.Corpo)
                ? "Assunto e corpo são obrigatórios para mensagens legadas."
                : null;

        if (int.TryParse(eventType, out _) ||
            !Enum.TryParse<NotificationType>(eventType, ignoreCase: true, out var type) ||
            !Enum.IsDefined(type) || type == NotificationType.LegacyHtml)
            return "Tipo de notificação inválido.";

        var name = Value(message, "nome", message.Nome);
        var senderName = Value(message, "nomeRemetente", null);
        var temporaryPassword = Value(message, "senhaTemporaria", message.SenhaTemporaria);
        var link = Value(message, "link", message.Link);

        if (name?.Length > 200 || senderName?.Length > 200 || temporaryPassword?.Length > 256 || link?.Length > 2048)
            return "Os dados do template excedem o tamanho permitido.";

        if ((type is NotificationType.PrimeiroAcesso or NotificationType.NovoUsuario or
             NotificationType.TenancyCriada or NotificationType.TenancyAtualizada or NotificationType.UsuarioAtualizado) &&
            string.IsNullOrWhiteSpace(name))
            return "Nome é obrigatório para este template.";

        if (type == NotificationType.PrimeiroAcesso && string.IsNullOrWhiteSpace(temporaryPassword))
            return "Senha temporária é obrigatória para primeiro acesso.";

        if (type == NotificationType.RecuperacaoSenha &&
            (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(link)))
            return "Nome e link são obrigatórios para recuperação de senha.";

        if (type == NotificationType.RecuperacaoSenha &&
            (!Uri.TryCreate(link, UriKind.Absolute, out var actionUri) ||
             (!string.Equals(actionUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
              !string.Equals(actionUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))))
            return "Link de recuperação inválido.";

        return null;
    }

    private static string? Value(EmailMessageDto message, string key, string? legacyValue)
    {
        if (message.Payload is null || !message.Payload.TryGetValue(key, out var value))
            return legacyValue;

        return value.ValueKind switch
        {
            System.Text.Json.JsonValueKind.String => value.GetString(),
            System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined => null,
            _ => value.ToString()
        };
    }
}
