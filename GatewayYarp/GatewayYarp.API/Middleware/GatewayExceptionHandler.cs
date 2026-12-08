using Microsoft.AspNetCore.Diagnostics;

namespace GatewayYarp.API.Middleware;

public sealed class GatewayExceptionHandler(ILogger<GatewayExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "Unhandled exception while processing gateway request {CorrelationId}.",
            httpContext.Items.TryGetValue(GatewaySecurityMiddleware.CorrelationIdItemName, out var correlationId)
                ? correlationId
                : httpContext.TraceIdentifier);

        if (httpContext.Response.HasStarted)
            return false;

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
            title = "Internal Server Error",
            status = StatusCodes.Status500InternalServerError
        }, cancellationToken);

        return true;
    }
}
