using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace GatewayYarp.Tests.Fixtures;

internal sealed class IdentityStubServer : IAsyncDisposable
{
    private readonly WebApplication _application;

    private IdentityStubServer(WebApplication application, string address)
    {
        _application = application;
        Address = address;
    }

    public string Address { get; }

    public static async Task<IdentityStubServer> StartAsync()
    {
        var port = GetAvailablePort();
        var address = $"http://127.0.0.1:{port}";
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(address);
        var application = builder.Build();
        application.Run(async context =>
        {
            context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            context.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(context.Response.Body, new
            {
                path = context.Request.Path.Value,
                method = context.Request.Method,
                tenantId = context.Request.Headers["X-Tenant-ID"].ToString(),
                authorization = context.Request.Headers.Authorization.ToString(),
                forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString(),
                forwardedProto = context.Request.Headers["X-Forwarded-Proto"].ToString(),
                forwardedHost = context.Request.Headers["X-Forwarded-Host"].ToString()
            });
        });

        await application.StartAsync();
        return new IdentityStubServer(application, address);
    }

    public async ValueTask DisposeAsync() => await _application.DisposeAsync();

    private static int GetAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
