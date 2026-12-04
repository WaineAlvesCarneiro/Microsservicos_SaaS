using System.Security.Cryptography;
using Identity.Application.Helpers;
using Identity.Domain.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace Identity.API.Security;

public sealed class DataProtectionSmtpPasswordProtector : ISmtpPasswordProtector
{
    private const string Prefix = "dp1:";
    private readonly IDataProtector _protector;

    public DataProtectionSmtpPasswordProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("IdentityService.Tenancy.SmtpPassword.v1");
    }

    public string Protect(string password) => Prefix + _protector.Protect(password);

    public string Unprotect(string protectedPassword)
    {
        if (protectedPassword.StartsWith(Prefix, StringComparison.Ordinal))
            return _protector.Unprotect(protectedPassword[Prefix.Length..]);

        try
        {
            return EncryptionHelper.DecryptLegacy(protectedPassword);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException or IOException)
        {
            throw new CryptographicException("The stored SMTP password could not be decrypted.", exception);
        }
    }
}
