using System.Text.Encodings.Web;

namespace MessagingService.Infrastructure.Email.Templates;

public static class TenancyAtualizada
{
    public static (string Subject, string HtmlBody) Render(string name)
    {
        var encodedName = HtmlEncoder.Default.Encode(name);
        return (
            "Dados da tenancy atualizados",
            $"<html><body><h2>Olá, {encodedName}</h2><p>Os dados cadastrais da sua tenancy foram atualizados.</p></body></html>");
    }
}
