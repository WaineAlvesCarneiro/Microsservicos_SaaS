using System.Text.Json;
using GatewayYarp.API.Middleware;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace GatewayYarp.API.DependencyInjection;

public static class GatewayPipelineExtensions
{
    public static WebApplication MapGatewayPipeline(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "GatewayYarp v1");
                options.DocumentTitle = "GatewayYarp";
                options.RoutePrefix = "swagger";
            });
        }

        app.UseExceptionHandler();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseMiddleware<GatewaySecurityMiddleware>();
        app.UseCors("GatewayCors");
        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<GatewayObservabilityMiddleware>();

        app.MapReverseProxy();

        app.MapHealthChecks("/health", CreateHealthCheckOptions())
            .AllowAnonymous()
            .DisableRateLimiting();
        app.MapHealthChecks("/health/ready", CreateHealthCheckOptions("ready"))
            .AllowAnonymous()
            .DisableRateLimiting();
        app.MapHealthChecks("/health/live", CreateHealthCheckOptions("live"))
            .AllowAnonymous()
            .DisableRateLimiting();

        app.MapGet("/", () => Results.Redirect("/swagger"))
            .ExcludeFromDescription();

        return app;
    }

    private static HealthCheckOptions CreateHealthCheckOptions(string? tag = null)
    {
        return new HealthCheckOptions
        {
            Predicate = check => tag is null || check.Tags.Contains(tag),
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                await JsonSerializer.SerializeAsync(context.Response.Body, new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(entry => new
                    {
                        name = entry.Key,
                        status = entry.Value.Status.ToString(),
                        description = entry.Value.Description,
                        duration = entry.Value.Duration.TotalMilliseconds
                    })
                }, cancellationToken: context.RequestAborted);
            }
        };
    }
}
