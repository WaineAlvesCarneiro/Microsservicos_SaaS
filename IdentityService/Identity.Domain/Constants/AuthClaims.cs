namespace Identity.Domain.Constants;

public static class AuthClaims
{
    public const string Subject = "sub";
    public const string JwtId = "jti";
    public const string IssuedAt = "iat";
    public const string Role = "role";
    public const string TenancyId = "tenant_id";
    public const string PrimeiroAcesso = "primeiroAcesso";
    public const string StatusAtivo = "statusAtivo";
    public const string TenancyAtiva = "TenancyAtiva";
    public const string TokenVersion = "token_version";

    public const string StatusAtivoValue = "Ativo";
    public const string StatusInativoValue = "Inativo";
    public const string TrueValue = "true";
    public const string FalseValue = "false";
}