using CondominioSaaS.Domain.Constants;
using CondominioSaaS.Domain.Enums;
using System.Security.Claims;

namespace CondominioSaaS.Application.Helpers;

public static class ClaimsPrincipalExtensions
{
    private const int DefaultId = 0;

    public static bool IsSuporte(this ClaimsPrincipal user) =>
        user.IsInRole(TipoRole.Suporte.ToString());

    public static bool IsSindico(this ClaimsPrincipal user) =>
        user.IsInRole(TipoRole.Sindico.ToString());

    public static bool IsPorteiro(this ClaimsPrincipal user) =>
        user.IsInRole(TipoRole.Porteiro.ToString());

    public static long GetTenancyId(this ClaimsPrincipal user) => 
        long.TryParse(user.FindFirst(AuthClaims.TenancyId)?.Value, out var id) ? id : DefaultId;

    public static string GetUserName(this ClaimsPrincipal user) =>
        user.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;

    public static TipoUserAtivo? GetUserStatus(this ClaimsPrincipal user) =>
        user.Claims.FirstOrDefault(c => c.Type == AuthClaims.StatusAtivo) is { } statusClaim
            && Enum.TryParse<TipoUserAtivo>(statusClaim.Value, out var result) ? result : null;

    public static TipoTenancyAtivo? GetTenancyStatus(this ClaimsPrincipal user) =>
        user.Claims.FirstOrDefault(c => c.Type == AuthClaims.TenancyAtiva) is { } statusClaim
            && Enum.TryParse<TipoTenancyAtivo>(statusClaim.Value, out var result) ? result : null;

    public static TipoRole? GetUserRole(this ClaimsPrincipal user) =>
        user.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role) is { } roleClaim
            && Enum.TryParse<TipoRole>(roleClaim.Value, out var result) ? result : null;
}