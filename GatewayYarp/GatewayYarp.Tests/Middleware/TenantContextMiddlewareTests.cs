using System.Security.Claims;
using GatewayYarp.API.Authorization;
using GatewayYarp.API.Middleware;
using GatewayYarp.API.MultiTenancy;
using GatewayYarp.Tests.Builders;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace GatewayYarp.Tests.Middleware;

public sealed class TenantContextMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_UsesClaimAndOverwritesUntrustedTenantHeader()
    {
        var context = new HttpContextBuilder()
            .WithHeader(TenantPropagationHeaders.TenantId, "999")
            .WithAuthenticatedTenant(42)
            .Build();
        var tenant = new TenantContext();
        var middleware = CreateMiddleware(httpContext =>
        {
            Assert.Equal("42", httpContext.Request.Headers[TenantPropagationHeaders.TenantId]);
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, tenant);

        Assert.Equal(42, tenant.TenantId);
        Assert.True(tenant.IsAuthenticated);
    }

    [Fact]
    public async Task InvokeAsync_RemovesTenantHeaderForAnonymousRequest()
    {
        var context = new HttpContextBuilder().WithHeader(TenantPropagationHeaders.TenantId, "999").Build();
        var tenant = new TenantContext();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context, tenant);

        Assert.False(context.Request.Headers.ContainsKey(TenantPropagationHeaders.TenantId));
        Assert.Null(tenant.TenantId);
    }

    [Theory]
    [InlineData("0", "Ativo")]
    [InlineData("-1", "Ativo")]
    [InlineData("not-a-number", "Ativo")]
    [InlineData("42", "Inativo")]
    public async Task InvokeAsync_RejectsMissingInvalidOrInactiveTenantClaim(string tenantId, string active)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(GatewayClaimNames.NormalizedTenantId, tenantId),
            new Claim(GatewayClaimNames.TenantActive, active)
        ], "Bearer"));
        var tenant = new TenantContext();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context, tenant);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Null(tenant.TenantId);
        Assert.False(context.Request.Headers.ContainsKey(TenantPropagationHeaders.TenantId));
    }

    [Fact]
    public async Task InvokeAsync_DoesNotLeakTenantBetweenRequests()
    {
        var tenant = new TenantContext();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);
        var firstRequest = new HttpContextBuilder().WithAuthenticatedTenant(42).Build();
        var secondRequest = new HttpContextBuilder().Build();

        await middleware.InvokeAsync(firstRequest, tenant);
        Assert.Equal(42, tenant.TenantId);

        await middleware.InvokeAsync(secondRequest, tenant);

        Assert.Null(tenant.TenantId);
        Assert.False(tenant.IsAuthenticated);
        Assert.False(secondRequest.Request.Headers.ContainsKey(TenantPropagationHeaders.TenantId));
    }

    private static TenantContextMiddleware CreateMiddleware(RequestDelegate next)
        => new(next, NullLogger<TenantContextMiddleware>.Instance);
}
