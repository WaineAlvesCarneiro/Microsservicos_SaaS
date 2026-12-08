using GatewayYarp.API.Configuration;
using GatewayYarp.API.Middleware;
using GatewayYarp.Tests.Builders;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GatewayYarp.Tests.Middleware;

public sealed class GatewaySecurityMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_AddsSecurityHeadersCorrelationAndRequestLimit()
    {
        var context = new HttpContextBuilder().Build();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"]);
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"]);
        Assert.False(string.IsNullOrEmpty(context.Response.Headers["Permissions-Policy"].ToString()));
        Assert.Equal("same-origin", context.Response.Headers["Cross-Origin-Opener-Policy"]);
        Assert.Equal(context.Response.Headers["X-Correlation-ID"], context.Request.Headers["X-Correlation-ID"]);
        Assert.True(context.Features.Get<IHttpMaxRequestBodySizeFeature>()?.IsReadOnly);
    }

    [Fact]
    public async Task InvokeAsync_PreservesValidCorrelationId()
    {
        var context = new HttpContextBuilder().WithHeader("X-Correlation-ID", "req-123_abc").Build();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal("req-123_abc", context.Response.Headers["X-Correlation-ID"]);
        Assert.Equal("req-123_abc", context.TraceIdentifier);
    }

    [Fact]
    public async Task InvokeAsync_ReplacesInvalidCorrelationId()
    {
        var context = new HttpContextBuilder().WithHeader("X-Correlation-ID", "bad value").Build();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.NotEqual("bad value", context.Response.Headers["X-Correlation-ID"].ToString());
        Assert.Matches("^[A-Fa-f0-9]{32}$", context.Response.Headers["X-Correlation-ID"].ToString());
    }

    [Theory]
    [InlineData("X-Evil", "value\r\nInjected")]
    [InlineData("X-Evil", "value\u0001Injected")]
    public async Task InvokeAsync_RejectsControlCharactersInRequestHeaders(string name, string value)
    {
        var context = new HttpContextBuilder().WithHeader(name, value).Build();
        var nextWasCalled = false;
        var middleware = CreateMiddleware(_ =>
        {
            nextWasCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.False(nextWasCalled);
    }

    [Fact]
    public async Task InvokeAsync_RejectsAmbiguousTransferEncodingAndContentLength()
    {
        var context = new HttpContextBuilder()
            .WithHeader("Content-Length", "10")
            .WithHeader("Transfer-Encoding", "chunked")
            .Build();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_EnforcesResponseBodyLimit()
    {
        var options = new SecurityOptions { ResponseBodySizeBytes = 1024 };
        var context = new HttpContextBuilder().Build();
        var middleware = CreateMiddleware(async httpContext =>
            await httpContext.Response.Body.WriteAsync(new byte[1025]));

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));
    }

    [Fact]
    public async Task InvokeAsync_AllowsResponseAtLimit()
    {
        var context = new HttpContextBuilder().Build();
        context.Response.Body = new MemoryStream();
        var middleware = CreateMiddleware(async httpContext =>
            await httpContext.Response.Body.WriteAsync(new byte[1024]));

        await middleware.InvokeAsync(context);

        Assert.Equal(1024, context.Response.Body.Length);
    }

    private static GatewaySecurityMiddleware CreateMiddleware(RequestDelegate next, SecurityOptions? options = null)
        => new(next, NullLogger<GatewaySecurityMiddleware>.Instance,
            Options.Create(options ?? new SecurityOptions { ResponseBodySizeBytes = 1024 }));
}
