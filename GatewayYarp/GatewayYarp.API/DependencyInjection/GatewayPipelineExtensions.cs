using GatewayYarp.API.Middleware;

namespace GatewayYarp.API.DependencyInjection;

public static class GatewayPipelineExtensions
{
    public static WebApplication MapGatewayPipeline(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "GatewayYarp v1");
            options.DocumentTitle = "GatewayYarp";
            options.RoutePrefix = "swagger";
        });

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

        app.MapHealthChecks("/health");

        app.MapGet("/", () => Results.Redirect("/swagger"))
            .ExcludeFromDescription();

        return app;
    }
}
