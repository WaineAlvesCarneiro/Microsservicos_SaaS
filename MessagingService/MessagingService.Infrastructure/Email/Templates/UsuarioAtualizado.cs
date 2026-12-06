using System.Text.Encodings.Web;

namespace MessagingService.Infrastructure.Email.Templates;

public static class UsuarioAtualizado
{
    public static (string Subject, string HtmlBody) Render(string name)
    {
        var encodedName = HtmlEncoder.Default.Encode(name);
        return (
            "Dados de usuário atualizados",
            $"<html><body><h2>Olá, {encodedName}</h2><p>Os dados do seu usuário foram atualizados.</p></body></html>");
    }
}
