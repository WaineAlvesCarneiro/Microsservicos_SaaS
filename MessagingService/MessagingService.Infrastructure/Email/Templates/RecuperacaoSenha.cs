using System.Text.Encodings.Web;

namespace MessagingService.Infrastructure.Email.Templates;

public static class RecuperacaoSenha
{
    public static (string Subject, string HtmlBody) Render(string recipientName, string actionUrl)
    {
        var name = HtmlEncoder.Default.Encode(recipientName);
        var url = HtmlEncoder.Default.Encode(actionUrl);

        return (
            "Recuperação de senha",
            $"<html><body><h2>Olá, {name}</h2><p>Recebemos uma solicitação para redefinir sua senha.</p><p><a href=\"{url}\">Redefinir senha</a></p><p>Se você não solicitou a recuperação, ignore esta mensagem.</p></body></html>");
    }
}
