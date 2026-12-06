using Identity.Domain.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace Identity.API.Security;

public sealed class DataProtectionOutboxPayloadProtector : IOutboxPayloadProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionOutboxPayloadProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("IdentityService.Outbox.Payload.v1");
    }

    public string Protect(string payload) => _protector.Protect(payload);

    public string Unprotect(string protectedPayload) => _protector.Unprotect(protectedPayload);
}
