using System.Security.Cryptography;
using System.Text;

namespace Identity.Application.Helpers;

public static class EncryptionHelper
{
    private static readonly string SecurityKey = "C0nd0m1n10Cl0udS3cur1tyK3y_2026!";
    private const int DefaultByte = 16;

    public static string DecryptLegacy(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText)) return cipherText;

        using Aes aesAlg = Aes.Create();
        aesAlg.Key = Encoding.UTF8.GetBytes(SecurityKey);
        aesAlg.IV = new byte[DefaultByte];

        ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

        using MemoryStream msDecrypt = new(Convert.FromBase64String(cipherText));
        using CryptoStream csDecrypt = new(msDecrypt, decryptor, CryptoStreamMode.Read);
        using StreamReader srDecrypt = new(csDecrypt);

        return srDecrypt.ReadToEnd();
    }
}