using GatewayYarp.API.Configuration;
using GatewayYarp.API.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.Configure(options =>
{
    options.ActivityTrackingOptions = ActivityTrackingOptions.TraceId |
                                      ActivityTrackingOptions.SpanId |
                                      ActivityTrackingOptions.ParentId;
});

if (!builder.Environment.IsDevelopment())
{
    builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
}
else
{
    builder.Logging.AddConsole(options => options.IncludeScopes = true);
}

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services
    .Configure<GatewayOptions>(builder.Configuration.GetSection(GatewayOptions.SectionName))
    .AddOptions<GatewayOptions>()
    .Bind(builder.Configuration.GetSection(GatewayOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddGatewayApi(builder.Configuration, builder.Environment);

var app = builder.Build();

app.MapGatewayPipeline();

app.Run();

public partial class Program;
