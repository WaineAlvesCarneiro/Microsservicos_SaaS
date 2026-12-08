using GatewayYarp.API.Configuration;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace GatewayYarp.API.Middleware;

public sealed class GatewaySecurityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GatewaySecurityMiddleware> _logger;
    private readonly SecurityOptions _options;

    public GatewaySecurityMiddleware(
        RequestDelegate next,
        ILogger<GatewaySecurityMiddleware> logger,
        IOptions<SecurityOptions> options)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (HasUnsafeRequestHeaders(context.Request.Headers))
        {
            _logger.LogWarning("Request rejected because unsafe or ambiguous HTTP headers were detected.");
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new
            {
                type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                title = "Bad Request",
                status = StatusCodes.Status400BadRequest
            });
            return;
        }

        var correlationHeader = _options.CorrelationIdHeaderName;
        var suppliedCorrelationId = context.Request.Headers[correlationHeader].ToString();
        var correlationId = IsValidCorrelationId(suppliedCorrelationId)
            ? suppliedCorrelationId
            : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Items[CorrelationIdItemName] = correlationId;
        context.Request.Headers[correlationHeader] = correlationId;
        context.Response.Headers[correlationHeader] = correlationId;

        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
        context.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";

        context.Features.Set<IHttpMaxRequestBodySizeFeature>(
            new PerRequestMaxRequestBodySizeFeature(_options.RequestBodySizeBytes));

        context.Response.Body = new ResponseSizeLimitStream(
            context.Response.Body,
            _options.ResponseBodySizeBytes,
            context);

        await _next(context);
    }

    public const string CorrelationIdItemName = "GatewayCorrelationId";

    private bool IsValidCorrelationId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > _options.MaxCorrelationIdLength)
            return false;

        return value.All(character =>
            character >= '0' && character <= '9' ||
            character >= 'A' && character <= 'Z' ||
            character >= 'a' && character <= 'z' ||
            character == '-' || character == '_' || character == '.');
    }

    private static bool HasUnsafeRequestHeaders(IHeaderDictionary headers)
    {
        foreach (var header in headers)
        {
            foreach (var value in header.Value)
            {
                if (value is null)
                    continue;

                foreach (var character in value)
                {
                    if (character == '\r' || character == '\n' || char.IsControl(character) && character != '\t')
                        return true;
                }
            }
        }

        var hasTransferEncoding = headers.ContainsKey("Transfer-Encoding");
        var hasContentLength = headers.ContentLength.HasValue;
        if (hasTransferEncoding && hasContentLength)
            return true;

        if (headers.TryGetValue("Connection", out var connectionValues))
        {
            foreach (var connectionValue in connectionValues)
            {
                foreach (var token in connectionValue?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [])
                {
                    if (token.Equals("transfer-encoding", StringComparison.OrdinalIgnoreCase) ||
                        token.Equals("content-length", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
        }

        return false;
    }

    private sealed class PerRequestMaxRequestBodySizeFeature(long maxRequestBodySize) : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly => true;
        public long? MaxRequestBodySize { get; set; } = maxRequestBodySize;
    }

    private sealed class ResponseSizeLimitStream : Stream
    {
        private readonly Stream _inner;
        private readonly long _limit;
        private readonly HttpContext _context;
        private long _written;

        public ResponseSizeLimitStream(Stream inner, long limit, HttpContext context)
        {
            _inner = inner;
            _limit = limit;
            _context = context;
        }

        public override bool CanRead => _inner.CanRead;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => _inner.CanWrite;
        public override long Length => _inner.Length;
        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        public override void Flush() => _inner.Flush();
        public override Task FlushAsync(CancellationToken cancellationToken) => _inner.FlushAsync(cancellationToken);

        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
        public override void SetLength(long value) => _inner.SetLength(value);

        public override void Write(byte[] buffer, int offset, int count)
        {
            EnsureLimit(count);
            _inner.Write(buffer, offset, count);
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            EnsureLimit(buffer.Length);
            await _inner.WriteAsync(buffer, cancellationToken);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => WriteAsyncCore(buffer, offset, count, cancellationToken);

        private async Task WriteAsyncCore(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            EnsureLimit(count);
            await _inner.WriteAsync(buffer.AsMemory(offset, count), cancellationToken);
        }

        private void EnsureLimit(int count)
        {
            if (_written > _limit - count)
            {
                _loggerLogWarning();
                throw new InvalidOperationException("Gateway response size limit exceeded.");
            }

            _written += count;
        }

        private void _loggerLogWarning()
        {
            if (_context.RequestServices.GetService(typeof(ILogger<GatewaySecurityMiddleware>)) is ILogger<GatewaySecurityMiddleware> logger)
                logger.LogWarning("Gateway rejected a downstream response exceeding {ResponseLimitBytes} bytes.", _limit);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _inner.Dispose();

            base.Dispose(disposing);
        }
    }
}
