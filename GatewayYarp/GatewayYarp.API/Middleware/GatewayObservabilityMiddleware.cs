using System.Diagnostics;
using System.Diagnostics.Metrics;
using GatewayYarp.API.MultiTenancy;

namespace GatewayYarp.API.Middleware;

public sealed class GatewayObservabilityMiddleware
{
    public const string RequestMetricName = "gateway.http.server.requests";

    private static readonly ActivitySource ActivitySource = new("GatewayYarp", "1.0");
    private static readonly Meter Meter = new("GatewayYarp", "1.0");
    private static readonly Counter<long> RequestCounter = Meter.CreateCounter<long>(
        RequestMetricName,
        unit: "{request}",
        description: "Number of gateway HTTP requests.");
    private static readonly Histogram<double> RequestDuration = Meter.CreateHistogram<double>(
        "gateway.http.server.request.duration",
        unit: "ms",
        description: "Gateway HTTP request duration.");
    private readonly RequestDelegate _next;
    private readonly ILogger<GatewayObservabilityMiddleware> _logger;

    public GatewayObservabilityMiddleware(
        RequestDelegate next,
        ILogger<GatewayObservabilityMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        var stopwatch = Stopwatch.StartNew();
        var correlationId = context.Items.TryGetValue(GatewaySecurityMiddleware.CorrelationIdItemName, out var value)
            ? value?.ToString()
            : context.TraceIdentifier;

        using var activity = ActivitySource.StartActivity("GatewayProxyRequest", ActivityKind.Internal);
        activity?.SetTag("gateway.correlation_id", correlationId);
        activity?.SetTag("gateway.tenant_id", tenantContext.TenantId?.ToString());
        activity?.SetTag("http.request.method", context.Request.Method);
        activity?.SetTag("url.path", context.Request.Path.Value);

        using (_logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId,
            ["TenantId"] = tenantContext.TenantId,
            ["TraceId"] = Activity.Current?.TraceId.ToString()
        }))
        {
            var requestFailed = false;
            try
            {
                await _next(context);
            }
            catch
            {
                requestFailed = true;
                activity?.SetStatus(ActivityStatusCode.Error);
                throw;
            }
            finally
            {
                stopwatch.Stop();
                var statusCode = requestFailed && !context.Response.HasStarted
                    ? StatusCodes.Status500InternalServerError
                    : context.Response.StatusCode;
                var metricTags = new TagList
                {
                    { "http.request.method", context.Request.Method },
                    { "http.response.status_code", statusCode }
                };
                RequestCounter.Add(1, metricTags);
                RequestDuration.Record(stopwatch.Elapsed.TotalMilliseconds, metricTags);
                activity?.SetTag("http.response.status_code", statusCode);
            }
        }
    }
}
