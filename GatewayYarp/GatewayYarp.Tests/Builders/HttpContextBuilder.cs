using System.Security.Claims;
using GatewayYarp.API.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace GatewayYarp.Tests.Builders;

internal sealed class HttpContextBuilder
{
    private readonly DefaultHttpContext _context = new();

    public HttpContextBuilder()
    {
        _context.RequestServices = new ServiceCollection().BuildServiceProvider();
    }

    public HttpContextBuilder WithAuthenticatedTenant(long tenantId, bool active = true)
    {
        _context.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(GatewayClaimNames.NormalizedTenantId, tenantId.ToString()),
            new Claim(GatewayClaimNames.TenantActive, active ? GatewayClaimNames.ActiveValue : "Inativo")
        ], "Bearer"));
        return this;
    }

    public HttpContextBuilder WithHeader(string name, string value)
    {
        _context.Request.Headers[name] = value;
        return this;
    }

    public DefaultHttpContext Build() => _context;
}
