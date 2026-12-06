using System.Text.Encodings.Web;

namespace MessagingService.Infrastructure.Email.Templates;

public static class NovoUsuario
{
    public static (string Subject, string HtmlBody) Render(string recipientName)
    {
        var name = HtmlEncoder.Default.Encode(recipientName);

        return (
            "Bem-vindo ao sistema",
            $"<html><body><h2>Bem-vindo, {name}</h2><p>Sua conta foi criada com sucesso.</p></body></html>");
    }
}
