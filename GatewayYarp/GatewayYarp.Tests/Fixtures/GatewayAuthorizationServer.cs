using GatewayYarp.API.Authorization;
using GatewayYarp.API.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace GatewayYarp.Tests.Fixtures;

internal sealed class GatewayAuthorizationServer : IAsyncDisposable
{
    private readonly IHost _host;

    private GatewayAuthorizationServer(IHost host, TestServer server)
    {
        _host = host;
        Client = server.CreateClient();
    }

    public HttpClient Client { get; }

    public static async Task<GatewayAuthorizationServer> CreateAsync()
    {
        var builder = new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseEnvironment("Testing")
                .UseTestServer()
                .ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Jwt:Issuer"] = Builders.TestJwtBuilder.Issuer,
                        ["Jwt:Audience"] = Builders.TestJwtBuilder.Audience,
                        ["Jwt:PublicKeyFile"] = Builders.TestJwtBuilder.PublicKeyFile,
                        ["Observability:Enabled"] = "false",
                        ["ReverseProxy:Clusters:identity:Destinations:identity-api:Address"] = "http://127.0.0.1:5004"
                    }))
                .ConfigureServices((context, services) =>
                    services.AddGatewayApi(context.Configuration, context.HostingEnvironment))
                .Configure(application =>
                {
                    application.UseRouting();
                    application.UseAuthentication();
                    application.UseAuthorization();
                    application.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/authenticated", () => Results.Ok("authenticated"))
                            .RequireAuthorization(GatewayPolicies.Authenticated);
                        endpoints.MapGet("/active-user", () => Results.Ok("active"))
                            .RequireAuthorization(GatewayPolicies.ActiveUser);
                        endpoints.MapGet("/tenant", () => Results.Ok("tenant"))
                            .RequireAuthorization(GatewayPolicies.TenantMember);
                        endpoints.MapGet("/admin", () => Results.Ok("admin"))
                            .RequireAuthorization(GatewayPolicies.Admin);
                    });
                }));

        var host = builder.Build();
        await host.StartAsync();
        return new GatewayAuthorizationServer(host, host.GetTestServer());
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
    }
}
