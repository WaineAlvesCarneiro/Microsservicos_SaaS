using System.Security.Cryptography;
using Identity.Application.Helpers;
using Identity.Domain.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace Identity.API.Security;

public sealed class DataProtectionSecretProtector
    : ISecretProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionSecretProtector(
        IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("SecretProtection");
    }

    public string Protect(string value)
        => _protector.Protect(value);

    public string Unprotect(string protectedValue)
        => _protector.Unprotect(protectedValue);
}