namespace GatewayYarp.API.Authorization;

public static class GatewayPolicies
{
    public const string Authenticated = "GatewayAuthenticated";
    public const string ActiveUser = "GatewayActiveUser";
    public const string TenantMember = "GatewayTenantMember";
    public const string Admin = "GatewayAdmin";
}
