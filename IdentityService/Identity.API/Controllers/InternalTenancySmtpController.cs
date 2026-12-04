using System.Security.Cryptography;
using System.Text;
using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Identity.API.Controllers;

[ApiController]
[Route("internal/tenancies")]
public sealed class InternalTenancySmtpController(
    ITenancyRepository tenancyRepository,
    ISmtpPasswordProtector passwordProtector,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("{tenancyId:long}/smtp")]
    public async Task<IActionResult> GetSmtpSettings(long tenancyId, CancellationToken cancellationToken)
    {
        var expectedKey = configuration["Messaging:ApiKey"];
        var suppliedKey = Request.Headers["X-Messaging-Api-Key"].ToString();
        if (string.IsNullOrWhiteSpace(expectedKey) || string.IsNullOrWhiteSpace(suppliedKey) ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedKey), Encoding.UTF8.GetBytes(suppliedKey)))
            return Unauthorized();

        var tenancy = await tenancyRepository.GetByIdAsync(tenancyId, cancellationToken);
        if (tenancy is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(tenancy.SmtpHost) || tenancy.SmtpPort is < 1 or > 65535 ||
            string.IsNullOrWhiteSpace(tenancy.Email) || string.IsNullOrWhiteSpace(tenancy.SmtpPassword))
            return Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "SMTP settings are incomplete.");

        return Ok(new TenancySmtpSettingsResponse(
            tenancy.SmtpHost,
            tenancy.SmtpPort,
            tenancy.Email,
            passwordProtector.Unprotect(tenancy.SmtpPassword!),
            tenancy.SmtpEnableSsl));
    }

    private sealed record TenancySmtpSettingsResponse(
        string SmtpHost,
        int SmtpPort,
        string Email,
        string SmtpPassword,
        bool SmtpEnableSsl);
}
