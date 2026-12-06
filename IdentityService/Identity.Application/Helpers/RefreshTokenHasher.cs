using System.Security.Cryptography;
using System.Text;

namespace Identity.Application.Helpers;

public static class RefreshTokenHasher
{
    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}
