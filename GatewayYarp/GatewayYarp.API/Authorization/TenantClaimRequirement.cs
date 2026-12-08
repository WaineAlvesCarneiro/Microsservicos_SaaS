using Microsoft.AspNetCore.Authorization;

namespace GatewayYarp.API.Authorization;

public sealed class TenantClaimRequirement : IAuthorizationRequirement
{
}

public sealed class TenantClaimHandler : AuthorizationHandler<TenantClaimRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TenantClaimRequirement requirement)
    {
        var tenantId = context.User.FindFirst(GatewayClaimNames.NormalizedTenantId)?.Value;

        if (long.TryParse(tenantId, out var parsedTenantId) && parsedTenantId > 0)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
