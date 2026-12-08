using System.Net;
using GatewayYarp.Tests.Fixtures;

namespace GatewayYarp.Tests.Integration;

public sealed class GatewayHealthCheckTests
{
    [Fact]
    public async Task HealthEndpoint_ReturnsHealthyWhenGatewayIsAvailable()
    {
        await using var identity = await IdentityStubServer.StartAsync();
        using var gateway = new GatewayWebApplicationFactory(identity.Address);
        using var client = gateway.CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Healthy", body);
    }

    [Fact]
    public async Task HealthEndpoint_RemainsAvailableWhenIdentityIsDownAndProxyReportsFailure()
    {
        using var gateway = new GatewayWebApplicationFactory("http://127.0.0.1:1");
        using var client = gateway.CreateClient();

        using var health = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        using var identityResponse = await client.GetAsync("/Auth", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.True((int)identityResponse.StatusCode >= 500);
    }
}
