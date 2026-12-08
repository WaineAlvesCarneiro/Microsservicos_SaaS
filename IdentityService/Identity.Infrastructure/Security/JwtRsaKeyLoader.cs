using System.Security.Cryptography;

namespace Identity.Infrastructure.Security;

public static class JwtRsaKeyLoader
{
    private const int MinimumKeySize = 2048;

    public static RSA LoadPrivateKey(string? path, string? baseDirectory = null) =>
        LoadKey(path, baseDirectory, requirePrivateKey: true);

    public static RSA LoadPublicKey(string? path, string? baseDirectory = null) =>
        LoadKey(path, baseDirectory, requirePrivateKey: false);

    public static bool MatchesPublicKey(RSA privateKey, RSA publicKey)
    {
        var privateParameters = privateKey.ExportParameters(includePrivateParameters: false);
        var publicParameters = publicKey.ExportParameters(includePrivateParameters: false);

        return CryptographicOperations.FixedTimeEquals(privateParameters.Modulus!, publicParameters.Modulus!) &&
               CryptographicOperations.FixedTimeEquals(privateParameters.Exponent!, publicParameters.Exponent!);
    }

    private static RSA LoadKey(string? path, string? baseDirectory, bool requirePrivateKey)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException(requirePrivateKey
                ? "Jwt:PrivateKeyFile is required."
                : "Jwt:PublicKeyFile is required.");

        var resolvedPath = Path.IsPathFullyQualified(path)
            ? path
            : Path.GetFullPath(path, baseDirectory ?? Directory.GetCurrentDirectory());

        if (!File.Exists(resolvedPath))
            throw new InvalidOperationException($"JWT key file was not found: {resolvedPath}");

        var pem = File.ReadAllText(resolvedPath);
        if (string.IsNullOrWhiteSpace(pem))
            throw new InvalidOperationException($"JWT key file is empty: {resolvedPath}");

        if (!requirePrivateKey && pem.Contains("PRIVATE KEY", StringComparison.Ordinal))
            throw new InvalidOperationException("JWT validators must be configured with a public key only.");

        var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
            var parameters = rsa.ExportParameters(requirePrivateKey);
            if (rsa.KeySize < MinimumKeySize || (requirePrivateKey && parameters.D is null))
                throw new InvalidOperationException($"JWT RSA key must be at least {MinimumKeySize} bits and contain the required key material.");

            return rsa;
        }
        catch (CryptographicException exception)
        {
            rsa.Dispose();
            throw new InvalidOperationException("JWT PEM key is invalid or does not contain the required RSA key material.", exception);
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }
}
