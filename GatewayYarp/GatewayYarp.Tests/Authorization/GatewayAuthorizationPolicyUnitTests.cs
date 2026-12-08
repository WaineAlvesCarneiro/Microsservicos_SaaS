using System.Security.Claims;
using GatewayYarp.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace GatewayYarp.Tests.Authorization;

public sealed class GatewayAuthorizationPolicyUnitTests
{
    [Theory]
    [InlineData("42", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("invalid", false)]
    [InlineData(null, false)]
    public async Task TenantClaimHandler_RequiresPositiveNumericTenant(string? tenantId, bool expected)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAuthorizationHandler, TenantClaimHandler>();
        var provider = services.BuildServiceProvider();
        var handler = provider.GetRequiredService<IAuthorizationHandler>();
        var principal = tenantId is null
            ? new ClaimsPrincipal(new ClaimsIdentity())
            : new ClaimsPrincipal(new ClaimsIdentity([new Claim(GatewayClaimNames.NormalizedTenantId, tenantId)], "Bearer"));
        var requirement = new TenantClaimRequirement();
        var context = new AuthorizationHandlerContext([requirement], principal, null);

        await handler.HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
    }
}
