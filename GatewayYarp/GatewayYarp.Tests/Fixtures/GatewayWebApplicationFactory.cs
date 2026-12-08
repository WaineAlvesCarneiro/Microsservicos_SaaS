using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace GatewayYarp.Tests.Fixtures;

internal sealed class GatewayWebApplicationFactory(string identityAddress, int rateLimitPermitLimit = 100)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Issuer", Builders.TestJwtBuilder.Issuer);
        builder.UseSetting("Jwt:Audience", Builders.TestJwtBuilder.Audience);
        builder.UseSetting("Jwt:PublicKeyFile", Builders.TestJwtBuilder.PublicKeyFile);
        builder.UseSetting("Security:RateLimitPermitLimit", rateLimitPermitLimit.ToString());
        builder.UseSetting("Security:RateLimitWindowSeconds", "60");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = Builders.TestJwtBuilder.Issuer,
                ["Jwt:Audience"] = Builders.TestJwtBuilder.Audience,
                ["Jwt:PublicKeyFile"] = Builders.TestJwtBuilder.PublicKeyFile,
                ["Observability:Enabled"] = "false",
                ["Observability:OtlpEndpoint"] = "not-an-endpoint",
                ["Security:RateLimitPermitLimit"] = rateLimitPermitLimit.ToString(),
                ["Security:RateLimitWindowSeconds"] = "60",
                ["Security:RateLimitQueueLimit"] = "0",
                ["ReverseProxy:Clusters:identity:Destinations:identity-api:Address"] = identityAddress
            };
            configuration.AddInMemoryCollection(settings);
        });
    }
}
