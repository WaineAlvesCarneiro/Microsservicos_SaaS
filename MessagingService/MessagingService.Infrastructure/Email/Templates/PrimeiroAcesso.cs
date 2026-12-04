using System.Text.Encodings.Web;

namespace MessagingService.Infrastructure.Email.Templates;

public static class PrimeiroAcesso
{
    public static (string Subject, string HtmlBody) Render(string recipientName, string temporaryPassword)
    {
        var name = HtmlEncoder.Default.Encode(recipientName);
        var password = HtmlEncoder.Default.Encode(temporaryPassword);

        return (
            "Defina sua senha de primeiro acesso",
            $"<html><body><h2>Bem-vindo, {name}</h2><p>Use a senha temporária abaixo para acessar sua conta e definir uma senha permanente:</p><p><strong>{password}</strong></p><p>Se você não esperava esta mensagem, contate o suporte.</p></body></html>");
    }
}
