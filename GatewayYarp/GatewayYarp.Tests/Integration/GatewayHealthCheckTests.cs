using System.Net;
using GatewayYarp.Tests.Fixtures;

namespace GatewayYarp.Tests.Integration;

public sealed class GatewayHealthCheckTests
{
    [Fact]
    public async Task HealthEndpoint_ReportsGatewayAndIdentityAsHealthyWhenBothAreAvailable()
    {
        await using var identity = await IdentityStubServer.StartAsync();
        using var gateway = new GatewayWebApplicationFactory(identity.Address);
        using var client = gateway.CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        using var readiness = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
        Assert.Contains("Gateway", body);
        Assert.Contains("IdentityService", body);
        Assert.Contains("Healthy", body);
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsServiceUnavailableWhenIdentityIsDown()
    {
        using var gateway = new GatewayWebApplicationFactory("http://127.0.0.1:1");
        using var client = gateway.CreateClient();

        using var health = await client.GetAsync("/health", TestContext.Current.CancellationToken);
        using var readiness = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        using var liveness = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        var body = await health.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, readiness.StatusCode);
        Assert.Equal(HttpStatusCode.OK, liveness.StatusCode);
        Assert.Contains("IdentityService", body);
        Assert.Contains("Unhealthy", body);
    }
}
