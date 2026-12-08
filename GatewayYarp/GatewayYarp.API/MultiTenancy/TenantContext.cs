namespace GatewayYarp.API.MultiTenancy;

public sealed class TenantContext : ITenantContext
{
    public long? TenantId { get; private set; }

    public bool IsAuthenticated => TenantId.HasValue;

    public void SetTenant(long tenantId)
    {
        if (tenantId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tenantId));

        TenantId = tenantId;
    }

    public void ClearTenant()
    {
        TenantId = null;
    }
}
