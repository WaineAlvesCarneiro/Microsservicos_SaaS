using System.Net;
using System.Security.Claims;
using GatewayYarp.API.Authorization;
using GatewayYarp.Tests.Builders;
using GatewayYarp.Tests.Fixtures;

namespace GatewayYarp.Tests.Integration;

public sealed class GatewayRateLimitingTests
{
    [Fact]
    public async Task GlobalLimiter_Returns429ForSameIpAcrossDifferentAuthenticatedTenantsAndUsers()
    {
        await using var identity = await IdentityStubServer.StartAsync();
        using var gateway = new GatewayWebApplicationFactory(identity.Address);
        using var client = gateway.CreateClient();

        for (var index = 0; index < 100; index++)
        {
            var token = new TestJwtBuilder()
                .WithIssuer("Identity.API")
                .WithAudience("Identity.API")
                .WithClaim(ClaimTypes.Name, $"user-{index}")
                .WithClaim(GatewayClaimNames.TenantId, (index + 1).ToString())
                .Build();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/Auth");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            request.Headers.TryAddWithoutValidation("X-Tenant-ID", "untrusted-client-tenant");
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejected = await client.GetAsync("/Auth", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.Contains("Retry-After"));
    }
}
