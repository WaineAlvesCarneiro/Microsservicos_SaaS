using System.Net;
using System.Net.Http.Headers;
using GatewayYarp.API.Authorization;
using GatewayYarp.Tests.Builders;
using GatewayYarp.Tests.Fixtures;

namespace GatewayYarp.Tests.Authorization;

public sealed class GatewayAuthorizationTests
{
    [Fact]
    public async Task AuthenticatedPolicy_Returns401WithoutTokenAnd200WithValidJwt()
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await server.Client.GetAsync("/authenticated", TestContext.Current.CancellationToken)).StatusCode);
        using var response = await SendToken(server.Client, "/authenticated", new TestJwtBuilder().Build(),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task JwtValidation_RejectsExpiredUnsignedWrongIssuerAudienceAndSignature()
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();
        var invalidTokens = new[]
        {
            new TestJwtBuilder().Expired().Build(),
            new TestJwtBuilder().Unsigned().Build(),
            new TestJwtBuilder().WithIssuer("wrong-issuer").Build(),
            new TestJwtBuilder().WithAudience("wrong-audience").Build(),
            new TestJwtBuilder().WithDifferentSigningKey().Build(),
            new TestJwtBuilder().WithHmacSha256().Build()
        };

        foreach (var token in invalidTokens)
        {
            using var response = await SendToken(server.Client, "/authenticated", token,
                TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task JwtValidation_RejectsRequiredIdentityAndTenantClaimsWhenMissing()
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();
        var invalidTokens = new[]
        {
            new TestJwtBuilder().WithoutClaim(GatewayClaimNames.Subject).Build(),
            new TestJwtBuilder().WithoutClaim(GatewayClaimNames.JwtId).Build(),
            new TestJwtBuilder().WithoutClaim(GatewayClaimNames.IssuedAt).Build(),
            new TestJwtBuilder().WithoutClaim(GatewayClaimNames.Role).Build(),
            new TestJwtBuilder().WithoutClaim(GatewayClaimNames.TenantId).Build(),
            new TestJwtBuilder().WithoutClaim(GatewayClaimNames.TokenVersion).Build()
        };

        foreach (var token in invalidTokens)
        {
            using var response = await SendToken(server.Client, "/authenticated", token,
                TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task AdminPolicy_Returns403WhenAuthenticatedRoleIsInsufficient()
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();
        var token = new TestJwtBuilder().WithRole("Usuario").Build();

        using var response = await SendToken(server.Client, "/admin", token,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("Suporte")]
    [InlineData("Sindico")]
    [InlineData("Porteiro")]
    public async Task AdminPolicy_AllowsConfiguredRoles(string role)
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();
        var token = new TestJwtBuilder().WithRole(role).Build();

        using var response = await SendToken(server.Client, "/admin", token,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TenantPolicy_RequiresValidTenantClaim()
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();
        var invalidTenantToken = new TestJwtBuilder().WithClaim(GatewayClaimNames.TenantId, "-4").Build();
        using var invalidResponse = await SendToken(server.Client, "/tenant", invalidTenantToken,
            TestContext.Current.CancellationToken);
        var validToken = new TestJwtBuilder().Build();
        using var validResponse = await SendToken(server.Client, "/tenant", validToken,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
    }

    [Fact]
    public async Task ActiveUserPolicy_RejectsInactivePrincipal()
    {
        await using var server = await GatewayAuthorizationServer.CreateAsync();
        var token = new TestJwtBuilder().WithClaim(GatewayClaimNames.UserActive, "Inativo").Build();

        using var response = await SendToken(server.Client, "/active-user", token,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Task<HttpResponseMessage> SendToken(
        HttpClient client,
        string path,
        string token,
        CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request, cancellationToken);
    }
}
