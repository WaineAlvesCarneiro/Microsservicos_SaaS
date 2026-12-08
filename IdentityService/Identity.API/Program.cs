using Identity.API.Configuration;
using Identity.API.HostedServices;
using Identity.API.Security;
using Identity.Application.Options;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Configs;
using Identity.Infrastructure.Configurations;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.ServicesJWT;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddDockerSecretFiles();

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
    .AddDbContextCheck<ApplicationDbContext>();

builder.Services.AddAppJsonOptions();

builder.Services.AddSwaggerAndSecurity();

var app = builder.Build();
app.Services.GetRequiredService<TokenService>();

app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Redirect("/swagger"));

if (!app.Environment.IsEnvironment("Testing"))
    await app.ApplyMigrationsWithRetryAsync();

app.UseRateLimiter();
app.UseAppMiddleware();
app.MapControllers();

app.Run();

public partial class Program { }