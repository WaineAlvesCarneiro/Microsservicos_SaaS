using CondominioSaaS.API.Endpoints;
using CondominioSaaS.Configurations.Configs;
using CondominioSaaS.Configurations.Configurations;

var builder = WebApplication.CreateBuilder(args);

builder.Host.AddAppLogging();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddMemoryCache();
builder.Services.AddMediatRAndValidators();
builder.Services.AddRepositories();
builder.Services.AddRabbitMQEmailTokenServices(builder.Configuration);
builder.Services.AddAppCorsPolicy(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAppAuthorizationPolicies();
builder.Services.AddHealthChecks();
builder.Services.AddAppJsonOptions();
builder.Services.AddSwaggerAndSecurity();

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Redirect("/swagger"));

if (!app.Environment.IsEnvironment("Testing"))
    await app.ApplyMigrationsWithRetryAsync();

app.UseAppMiddleware(app.Environment);
app.MapControllers();

app.MapEnumsEndpoints();
app.MapImovelEndpoints();

app.Run();

public partial class Program { }
