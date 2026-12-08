using System.Security.Claims;
using GatewayYarp.API.Authorization;
using GatewayYarp.API.Configuration;
using GatewayYarp.API.Middleware;
using GatewayYarp.API.MultiTenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GatewayYarp.Tests;

public sealed class GatewaySecurityMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_AddsSecurityAndCorrelationHeaders()
    {
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection().BuildServiceProvider();
        var middleware = new GatewaySecurityMiddleware(
            _ => Task.CompletedTask,
            NullLogger<GatewaySecurityMiddleware>.Instance,
            Options.Create(new SecurityOptions()));

        await middleware.InvokeAsync(context);

        Assert.True(context.Response.Headers.ContainsKey("X-Correlation-ID"));
        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"]);
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"]);
        Assert.False(string.IsNullOrEmpty(context.Response.Headers["Permissions-Policy"].ToString()));
    }

    [Fact]
    public async Task InvokeAsync_RejectsHeaderWithLineBreak()
    {
        var context = new DefaultHttpContext();
        context.RequestServices = new ServiceCollection().BuildServiceProvider();
        context.Request.Headers["X-Test"] = "value\r\nInjected";
        var middleware = new GatewaySecurityMiddleware(
            _ => Task.CompletedTask,
            NullLogger<GatewaySecurityMiddleware>.Instance,
            Options.Create(new SecurityOptions()));

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task TenantContextMiddleware_OverwritesClientHeaderFromClaim()
    {
        var context = new DefaultHttpContext();
        var services = new ServiceCollection().BuildServiceProvider();
        context.RequestServices = services;
        context.Request.Headers[TenantPropagationHeaders.TenantId] = "999";
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(GatewayClaimNames.NormalizedTenantId, "42"),
                new Claim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue)
            ],
            "Bearer"));

        var tenantContext = new TenantContext();
        var middleware = new TenantContextMiddleware(
            nextContext =>
            {
                Assert.Equal("42", nextContext.Request.Headers[TenantPropagationHeaders.TenantId]);
                return Task.CompletedTask;
            },
            NullLogger<TenantContextMiddleware>.Instance);

        await middleware.InvokeAsync(context, tenantContext);

        Assert.Equal(42, tenantContext.TenantId);
        Assert.True(tenantContext.IsAuthenticated);
    }

    [Fact]
    public async Task TenantContextMiddleware_RemovesClientHeaderWhenUnauthenticated()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[TenantPropagationHeaders.TenantId] = "999";
        var tenantContext = new TenantContext();
        var middleware = new TenantContextMiddleware(
            _ => Task.CompletedTask,
            NullLogger<TenantContextMiddleware>.Instance);

        await middleware.InvokeAsync(context, tenantContext);

        Assert.False(context.Request.Headers.ContainsKey(TenantPropagationHeaders.TenantId));
        Assert.False(tenantContext.IsAuthenticated);
    }

    [Fact]
    public async Task TenantContextMiddleware_RejectsInvalidTenantClaim()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(GatewayClaimNames.NormalizedTenantId, "-1"),
                new Claim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue)
            ],
            "Bearer"));
        var tenantContext = new TenantContext();
        var middleware = new TenantContextMiddleware(
            _ => Task.CompletedTask,
            NullLogger<TenantContextMiddleware>.Instance);

        await middleware.InvokeAsync(context, tenantContext);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.False(tenantContext.IsAuthenticated);
        Assert.False(context.Request.Headers.ContainsKey(TenantPropagationHeaders.TenantId));
    }

    [Fact]
    public async Task GatewayObservabilityMiddleware_CompletesRequestWithTenantAndCorrelationContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/Auth";
        context.Items[GatewaySecurityMiddleware.CorrelationIdItemName] = "correlation-123";
        var tenantContext = new TenantContext();
        tenantContext.SetTenant(42);
        var middleware = new GatewayObservabilityMiddleware(
            nextContext =>
            {
                nextContext.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            NullLogger<GatewayObservabilityMiddleware>.Instance);

        await middleware.InvokeAsync(context, tenantContext);

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(context.TraceIdentifier));
    }
}
