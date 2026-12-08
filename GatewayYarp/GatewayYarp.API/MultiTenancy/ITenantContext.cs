namespace GatewayYarp.API.MultiTenancy;

public interface ITenantContext
{
    long? TenantId { get; }

    bool IsAuthenticated { get; }

    void SetTenant(long tenantId);

    void ClearTenant();
}
