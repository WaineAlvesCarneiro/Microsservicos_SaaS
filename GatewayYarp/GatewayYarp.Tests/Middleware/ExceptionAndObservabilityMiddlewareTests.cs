using System.Diagnostics;
using System.Diagnostics.Metrics;
using GatewayYarp.API.Middleware;
using GatewayYarp.API.MultiTenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace GatewayYarp.Tests.Middleware;

public sealed class ExceptionAndObservabilityMiddlewareTests
{
    [Fact]
    public async Task ExceptionHandler_ReturnsProblemDetailsWithoutLeakingException()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var handler = new GatewayExceptionHandler(NullLogger<GatewayExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException("private error"),
            TestContext.Current.CancellationToken);

        context.Response.Body.Position = 0;
        using var document = await System.Text.Json.JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.StartsWith("application/json", context.Response.ContentType);
        Assert.Equal("Internal Server Error", document.RootElement.GetProperty("title").GetString());
        Assert.DoesNotContain("private error", document.RootElement.ToString());
    }

    [Fact]
    public async Task ExceptionHandler_DeclinesWhenResponseHasStarted()
    {
        var context = new DefaultHttpContext();
        context.Features.Set<Microsoft.AspNetCore.Http.Features.IHttpResponseFeature>(new StartedHttpResponseFeature());
        var handler = new GatewayExceptionHandler(NullLogger<GatewayExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(context, new InvalidOperationException(), CancellationToken.None);

        Assert.False(handled);
    }

    private sealed class StartedHttpResponseFeature : Microsoft.AspNetCore.Http.Features.IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = Stream.Null;
        public bool HasStarted => true;
        public void OnStarting(Func<object, Task> callback, object state) { }
        public void OnCompleted(Func<object, Task> callback, object state) { }
    }

    [Fact]
    public async Task ObservabilityMiddleware_RecordsFailedRequestAndPreservesException()
    {
        int? observedStatusCode = null;
        using var meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Name == GatewayObservabilityMiddleware.RequestMetricName)
                    listener.EnableMeasurementEvents(instrument);
            }
        };
        meterListener.SetMeasurementEventCallback<long>((instrument, _, tags, _) =>
        {
            if (instrument.Name != GatewayObservabilityMiddleware.RequestMetricName)
                return;

            foreach (var tag in tags)
            {
                if (tag.Key == "http.response.status_code")
                    observedStatusCode = (int)tag.Value!;
            }
        });
        meterListener.Start();

        var context = new DefaultHttpContext();
        var middleware = new GatewayObservabilityMiddleware(
            _ => throw new InvalidOperationException("request failed"),
            NullLogger<GatewayObservabilityMiddleware>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context, new TenantContext()));

        Assert.Equal(StatusCodes.Status500InternalServerError, observedStatusCode);
    }

    [Fact]
    public async Task ObservabilityMiddleware_EmitsActivityAndRequestMetric()
    {
        var stoppedActivity = default(Activity);
        using var activityListener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "GatewayYarp",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (Equals(activity.GetTagItem("gateway.correlation_id"), "corr-observed"))
                    stoppedActivity = activity;
            }
        };
        ActivitySource.AddActivityListener(activityListener);

        long requestCount = 0;
        var requestDurationObserved = false;
        var metricContainsTenantId = false;
        var durationMetricContainsTenantId = false;
        using var meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Name is GatewayObservabilityMiddleware.RequestMetricName or "gateway.http.server.request.duration")
                    listener.EnableMeasurementEvents(instrument);
            }
        };
        meterListener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) =>
        {
            if (instrument.Name != GatewayObservabilityMiddleware.RequestMetricName)
                return;

            requestCount += measurement;
            foreach (var tag in tags)
            {
                if (tag.Key == "gateway.tenant_id")
                    metricContainsTenantId = true;
            }
        });
        meterListener.SetMeasurementEventCallback<double>((instrument, _, tags, _) =>
        {
            if (instrument.Name != "gateway.http.server.request.duration")
                return;

            requestDurationObserved = true;
            foreach (var tag in tags)
            {
                if (tag.Key == "gateway.tenant_id")
                    durationMetricContainsTenantId = true;
            }
        });
        meterListener.Start();

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/tenant/data";
        context.Items[GatewaySecurityMiddleware.CorrelationIdItemName] = "corr-observed";
        var tenant = new TenantContext();
        tenant.SetTenant(987654321);
        var middleware = new GatewayObservabilityMiddleware(
            httpContext =>
            {
                httpContext.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            NullLogger<GatewayObservabilityMiddleware>.Instance);

        await middleware.InvokeAsync(context, tenant);

        Assert.Equal(1, requestCount);
        Assert.True(requestDurationObserved);
        Assert.False(metricContainsTenantId);
        Assert.False(durationMetricContainsTenantId);
        Assert.NotNull(stoppedActivity);
        Assert.Equal("corr-observed", stoppedActivity.GetTagItem("gateway.correlation_id"));
        Assert.Equal("987654321", stoppedActivity.GetTagItem("gateway.tenant_id"));
        Assert.Equal(StatusCodes.Status200OK, stoppedActivity.GetTagItem("http.response.status_code"));
    }
}
