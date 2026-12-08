using System.Security.Claims;
using GatewayYarp.API.Authorization;
using GatewayYarp.API.MultiTenancy;

namespace GatewayYarp.API.Middleware;

public sealed class TenantContextMiddleware
{
    public const string TenantContextItemName = "GatewayTenantContext";

    private readonly RequestDelegate _next;
    private readonly ILogger<TenantContextMiddleware> _logger;

    public TenantContextMiddleware(
        RequestDelegate next,
        ILogger<TenantContextMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        tenantContext.ClearTenant();
        context.Request.Headers.Remove(TenantPropagationHeaders.TenantId);

        var user = context.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Items[TenantContextItemName] = tenantContext;
            await _next(context);
            return;
        }

        var normalizedTenantId = user.FindFirst(GatewayClaimNames.NormalizedTenantId)?.Value;
        var tenantActive = user.FindFirst(GatewayClaimNames.TenantActive)?.Value;

        if (!long.TryParse(normalizedTenantId, out var tenantId) ||
            tenantId <= 0 ||
            !string.Equals(tenantActive, GatewayClaimNames.ActiveValue, StringComparison.Ordinal))
        {
            _logger.LogWarning("Tenant context rejected because the authenticated principal has no valid tenant claim.");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
                title = "Unauthorized",
                status = StatusCodes.Status401Unauthorized
            });
            return;
        }

        tenantContext.SetTenant(tenantId);
        context.Request.Headers[TenantPropagationHeaders.TenantId] = tenantId.ToString();
        context.Items[TenantContextItemName] = tenantContext;

        await _next(context);
    }
}
