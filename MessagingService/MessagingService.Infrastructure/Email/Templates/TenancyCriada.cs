using System.Text.Encodings.Web;

namespace MessagingService.Infrastructure.Email.Templates;

public static class TenancyCriada
{
    public static (string Subject, string HtmlBody) Render(string name)
    {
        var encodedName = HtmlEncoder.Default.Encode(name);
        return (
            "Tenancy cadastrada com sucesso",
            $"<html><body><h2>Bem-vindo, {encodedName}</h2><p>Sua tenancy foi cadastrada com sucesso.</p></body></html>");
    }
}
