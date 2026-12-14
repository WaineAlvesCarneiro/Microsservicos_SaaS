using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using GatewayYarp.API.MultiTenancy;
using GatewayYarp.Tests.Builders;
using GatewayYarp.Tests.Fixtures;

namespace GatewayYarp.Tests.Integration;

[Collection(GatewayTestCollection.Name)]
public sealed class GatewayRoutingIntegrationTests(GatewayTestFixture fixture)
{
    [Theory]
    [InlineData("/Auth/login")]
    [InlineData("/Auth/refresh")]
    public async Task AnonymousIdentityRoutes_ForwardRequestToIdentity(string path)
    {
        using var response = await fixture.Client.GetAsync(path, TestContext.Current.CancellationToken);
        using var payload = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            options: default,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(path, payload.RootElement.GetProperty("path").GetString());
    }

    // Teste de rota inválida /Auth/refresh-token, na Identity.API a rota verdadeira é refresh.
    [Fact]
    public async Task PreviousRefreshRoute_IsNotProxied()
    {
        using var response = await fixture.Client.GetAsync("/Auth/refresh-token", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task IdentityUnavailable_Returns502AndCorrelationId()
    {
        using var gateway = new GatewayWebApplicationFactory("http://127.0.0.1:1");
        using var client = gateway.CreateClient();
        using var response = await client.GetAsync("/Auth/login", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.True(response.Headers.Contains("X-Correlation-ID"));
    }

    [Fact]
    public async Task AnonymousLoginRoute_OverwritesUntrustedForwardedClientIp()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Auth/login");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "198.51.100.77");

        using var response = await fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
        using var payload = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            options: default,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEqual("198.51.100.77", payload.RootElement.GetProperty("forwardedFor").GetString());
    }

    [Theory]
    [InlineData("/Auth")]
    [InlineData("/Auth/profile")]
    [InlineData("/Auth/logout")]
    [InlineData("/Tenancy")]
    [InlineData("/Tenancy/42")]
    public async Task ProtectedIdentityRoutes_Return401WithoutToken(string path)
    {
        using var response = await fixture.Client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UnconfiguredPath_IsNotImplicitlyProxied()
    {
        using var response = await fixture.Client.GetAsync("/internal/private", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GatewayToIdentity_ForwardsJwtAndAuthoritativeTenantAndSecurityHeaders()
    {
        var token = new TestJwtBuilder()
            .WithIssuer("Identity.API")
            .WithAudience("Identity.API")
            .Build();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/Auth/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.TryAddWithoutValidation(TenantPropagationHeaders.TenantId, "999");
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", "integration-correlation-01");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "198.51.100.77");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Host", "attacker.invalid");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");

        using var response = await fixture.Client.SendAsync(request, TestContext.Current.CancellationToken);
        using var payload = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            options: default,
            cancellationToken: TestContext.Current.CancellationToken);
        var identityRequest = payload.RootElement;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("42", identityRequest.GetProperty("tenantId").GetString());
        Assert.Equal($"Bearer {token}", identityRequest.GetProperty("authorization").GetString());
        Assert.Contains("integration-correlation-01", response.Headers.GetValues("X-Correlation-ID"));
        Assert.Contains("default-src 'none'; frame-ancestors 'none'; base-uri 'none'",
            response.Headers.GetValues("Content-Security-Policy"));
        Assert.NotEqual("198.51.100.77", identityRequest.GetProperty("forwardedFor").GetString());
        Assert.Equal("http", identityRequest.GetProperty("forwardedProto").GetString());
        Assert.NotEqual("attacker.invalid", identityRequest.GetProperty("forwardedHost").GetString());
    }
}
