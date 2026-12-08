namespace GatewayYarp.API.Authorization;

public static class GatewayClaimNames
{
    public const string Subject = "sub";
    public const string JwtId = "jti";
    public const string IssuedAt = "iat";
    public const string Role = "role";
    public const string TenantId = "tenant_id";
    public const string FirstAccess = "primeiroAcesso";
    public const string UserActive = "statusAtivo";
    public const string TenantActive = "TenancyAtiva";
    public const string TokenVersion = "token_version";
    public const string NormalizedTenantId = "tenant_id";

    public const string ActiveValue = "Ativo";
    public const string FirstAccessCompletedValue = "false";
    public const string FirstAccessRequiredValue = "true";
}
