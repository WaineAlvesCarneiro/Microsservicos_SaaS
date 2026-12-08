using Identity.API.Configuration;
using Identity.API.HealthChecks;
using Identity.API.HostedServices;
using Identity.API.Security;
using Identity.Application.Options;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Configs;
using Identity.Infrastructure.Configurations;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.ServicesJWT;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddDockerSecretFiles();

var trustedProxyNetworks = builder.Configuration
    .GetSection("ForwardedHeaders:KnownNetworks")
    .Get<string[]>() ?? [];
if (builder.Environment.IsProduction() && trustedProxyNetworks.Length == 0)
    throw new InvalidOperationException("ForwardedHeaders:KnownNetworks must contain the trusted Gateway network CIDR in production.");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();

    foreach (var trustedProxyNetwork in trustedProxyNetworks)
    {
        if (!System.Net.IPNetwork.TryParse(trustedProxyNetwork, out var network))
            throw new InvalidOperationException($"Invalid trusted Gateway network CIDR: {trustedProxyNetwork}");

        options.KnownIPNetworks.Add(network);
    }
});

builder.Services.Configure<OwnerCompanyOptions>(
    builder.Configuration.GetSection("OwnerCompany"));
builder.Services.AddDataProtection()
    .SetApplicationName("IdentityService")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aspnet", "DataProtection-Keys")));
builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
builder.Services.AddSingleton<IOutboxPayloadProtector, DataProtectionOutboxPayloadProtector>();

builder.Host.AddAppLogging();
builder.Services.AddDatabase(
    builder.Configuration, builder.Environment);
builder.Services.AddMemoryCache();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("Login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

builder.Services.AddMediatRAndValidators();
builder.Services.AddRepositories();

builder.Services.AddRabbitMQEmailTokenServices(
    builder.Configuration);
if (!builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<OutboxDispatcher>();

builder.Services.AddAppCorsPolicy(
    builder.Configuration);

builder.Services.AddJwtAuthentication(
    builder.Configuration,
    builder.Environment);
builder.Services.AddAppAuthorizationPolicies();

builder.Services
    .AddHealthChecks()
    .AddCheck("IdentityService", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddCheck<SqlServerHealthCheck>(
        "SqlServer",
        tags: ["ready"],
        timeout: TimeSpan.FromSeconds(3))
    .AddCheck<RabbitMqHealthCheck>(
        "RabbitMQ",
        tags: ["ready"],
        timeout: TimeSpan.FromSeconds(3));

builder.Services.AddAppJsonOptions();

builder.Services.AddSwaggerAndSecurity();

var app = builder.Build();
app.Services.GetRequiredService<TokenService>();

app.MapHealthChecks("/health")
    .AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
})
    .AllowAnonymous();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live")
})
    .AllowAnonymous();
app.MapGet("/", () => Results.Redirect("/swagger"));

if (!app.Environment.IsEnvironment("Testing"))
    await app.ApplyMigrationsWithRetryAsync();

app.UseForwardedHeaders();
app.UseRateLimiter();
app.UseAppMiddleware();
app.MapControllers();

app.Run();

public partial class Program { }