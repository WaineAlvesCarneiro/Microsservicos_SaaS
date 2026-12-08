using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using GatewayYarp.API.Authorization;
using GatewayYarp.API.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Threading.RateLimiting;
using GatewayYarp.API.Middleware;
using GatewayYarp.API.MultiTenancy;
using GatewayYarp.API.HealthChecks;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace GatewayYarp.API.DependencyInjection;

public static class GatewayApiServiceCollectionExtensions
{
    private const int MinimumRsaKeySize = 2048;

    public static IServiceCollection AddGatewayApi(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var jwtOptions = configuration
            .GetRequiredSection(JwtOptions.SectionName)
            .Get<JwtOptions>() ?? throw new InvalidOperationException("Jwt configuration is missing.");

        if (string.IsNullOrWhiteSpace(jwtOptions.Issuer))
            throw new InvalidOperationException("Jwt:Issuer is required.");

        if (string.IsNullOrWhiteSpace(jwtOptions.Audience))
            throw new InvalidOperationException("Jwt:Audience is required.");

        var publicKey = ResolvePublicKey(jwtOptions, environment);

        services
            .AddOptions<SecurityOptions>()
            .Bind(configuration.GetSection(SecurityOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var securityOptions = configuration
            .GetSection(SecurityOptions.SectionName)
            .Get<SecurityOptions>() ?? new SecurityOptions();

        var observabilityBuilder = services
            .AddOptions<ObservabilityOptions>()
            .Bind(configuration.GetSection(ObservabilityOptions.SectionName));

        var observabilityOptions = configuration
            .GetSection(ObservabilityOptions.SectionName)
            .Get<ObservabilityOptions>() ?? new ObservabilityOptions();

        if (observabilityOptions.Enabled)
        {
            observabilityBuilder
                .ValidateDataAnnotations()
                .ValidateOnStart();

            if (!Enum.TryParse<OtlpExportProtocol>(observabilityOptions.Protocol, true, out var otlpProtocol) ||
                !Enum.IsDefined(otlpProtocol))
            {
                throw new InvalidOperationException(
                    $"Observability:Protocol must be a supported OTLP protocol; received '{observabilityOptions.Protocol}'.");
            }

            if (!Uri.TryCreate(observabilityOptions.OtlpEndpoint, UriKind.Absolute, out var otlpEndpoint) ||
                otlpEndpoint.Scheme is not ("http" or "https"))
            {
                throw new InvalidOperationException(
                    "Observability:OtlpEndpoint must be an absolute HTTP or HTTPS URL when observability is enabled.");
            }

            services.AddLogging(logging => logging.AddOpenTelemetry(options =>
            {
                options.IncludeScopes = true;
                options.IncludeFormattedMessage = true;
                options.ParseStateValues = true;
                options.SetResourceBuilder(OpenTelemetry.Resources.ResourceBuilder.CreateDefault().AddService(
                    observabilityOptions.ServiceName,
                    serviceNamespace: observabilityOptions.ServiceNamespace,
                    serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0"));
                options.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = otlpEndpoint;
                    exporter.Protocol = otlpProtocol;
                    exporter.TimeoutMilliseconds = observabilityOptions.ExportTimeoutMilliseconds;
                });
            }));

            services
                .AddOpenTelemetry()
                .ConfigureResource(resource => resource
                    .AddService(
                        observabilityOptions.ServiceName,
                        serviceNamespace: observabilityOptions.ServiceNamespace,
                        serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0"))
                .WithTracing(tracing => tracing
                    .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(observabilityOptions.SamplingRatio)))
                    .AddSource("GatewayYarp")
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(exporter =>
                    {
                        exporter.Endpoint = otlpEndpoint;
                        exporter.Protocol = otlpProtocol;
                        exporter.TimeoutMilliseconds = observabilityOptions.ExportTimeoutMilliseconds;
                    }))
                .WithMetrics(metrics => metrics
                    .AddMeter("GatewayYarp")
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(exporter =>
                    {
                        exporter.Endpoint = otlpEndpoint;
                        exporter.Protocol = otlpProtocol;
                        exporter.TimeoutMilliseconds = observabilityOptions.ExportTimeoutMilliseconds;
                    }));
        }

        services.Configure<KestrelServerOptions>(options =>
        {
            options.AddServerHeader = false;
            options.Limits.MaxRequestBodySize = securityOptions.RequestBodySizeBytes;
            options.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
            options.Limits.MaxRequestLineSize = 8 * 1024;
            options.Limits.MaxRequestBufferSize = 128 * 1024;
            options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30);
            options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
        });

        services.AddExceptionHandler<GatewayExceptionHandler>();
        services.AddProblemDetails();
        services.AddHsts(options =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
            options.Preload = true;
        });

        services.AddCors(options =>
        {
            options.AddPolicy("GatewayCors", policy =>
            {
                if (securityOptions.AllowedCorsOrigins.Length > 0)
                    policy.WithOrigins(securityOptions.AllowedCorsOrigins);
                else
                    policy.SetIsOriginAllowed(_ => false);

                policy.WithMethods(securityOptions.AllowedCorsMethods);
                policy.WithHeaders(securityOptions.AllowedCorsHeaders);
            });
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    securityOptions.RateLimitWindowSeconds.ToString(CultureInfo.InvariantCulture);

                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    type = "https://tools.ietf.org/html/rfc6585#section-4",
                    title = "Too Many Requests",
                    status = StatusCodes.Status429TooManyRequests
                }, cancellationToken);
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = securityOptions.RateLimitPermitLimit,
                    Window = TimeSpan.FromSeconds(securityOptions.RateLimitWindowSeconds),
                    QueueLimit = securityOptions.RateLimitQueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    AutoReplenishment = true
                });
            });
        });

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.SaveToken = false;
                options.IncludeErrorDetails = environment.IsDevelopment();

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = publicKey,
                    ClockSkew = TimeSpan.Zero,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    NameClaimType = GatewayClaimNames.Subject,
                    RoleClaimType = GatewayClaimNames.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILogger<JwtBearerEvents>>();
                        logger.LogWarning("JWT authentication failed: {Error}", context.Exception.Message);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        var principal = context.Principal;
                        if (principal is null)
                        {
                            context.Fail("JWT principal is missing.");
                            return Task.CompletedTask;
                        }

                        var subject = principal.FindFirst(GatewayClaimNames.Subject)?.Value;
                        var jwtId = principal.FindFirst(GatewayClaimNames.JwtId)?.Value;
                        var issuedAtClaim = principal.FindFirst(GatewayClaimNames.IssuedAt)?.Value;
                        var tenantId = principal.FindFirst(GatewayClaimNames.TenantId)?.Value;
                        var firstAccess = principal.FindFirst(GatewayClaimNames.FirstAccess)?.Value;
                        var userActive = principal.FindFirst(GatewayClaimNames.UserActive)?.Value;
                        var tenantActive = principal.FindFirst(GatewayClaimNames.TenantActive)?.Value;
                        var tokenVersion = principal.FindFirst(GatewayClaimNames.TokenVersion)?.Value;

                        if (                            string.IsNullOrWhiteSpace(subject) ||
                            string.IsNullOrWhiteSpace(jwtId) ||
                            !long.TryParse(issuedAtClaim, out var issuedAt) ||
                            issuedAt < 0 || issuedAt > DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                            string.IsNullOrWhiteSpace(principal.FindFirst(GatewayClaimNames.Role)?.Value) ||
                            !long.TryParse(tenantId, out var parsedTenantId) ||
                            parsedTenantId <= 0 ||
                            !int.TryParse(tokenVersion, out var parsedTokenVersion) ||
                            parsedTokenVersion < 0 ||
                            !string.Equals(firstAccess, GatewayClaimNames.FirstAccessCompletedValue, StringComparison.Ordinal) ||
                            !string.Equals(userActive, GatewayClaimNames.ActiveValue, StringComparison.Ordinal) ||
                            !string.Equals(tenantActive, GatewayClaimNames.ActiveValue, StringComparison.Ordinal))
                        {
                            var logger = context.HttpContext.RequestServices
                                .GetRequiredService<ILogger<JwtBearerEvents>>();
                            logger.LogWarning("JWT rejected because required identity or multi-tenant claims are missing or invalid.");
                            context.Fail("Required JWT claims are missing or invalid.");
                            return Task.CompletedTask;
                        }

                        foreach (var identity in principal.Identities.OfType<ClaimsIdentity>())
                        {
                            var existing = identity.FindFirst(GatewayClaimNames.NormalizedTenantId);
                            if (existing is not null)
                                identity.RemoveClaim(existing);

                            identity.AddClaim(new Claim(GatewayClaimNames.NormalizedTenantId, parsedTenantId.ToString()));
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(GatewayPolicies.Authenticated, policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
            });

            options.AddPolicy(GatewayPolicies.ActiveUser, policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(GatewayClaimNames.FirstAccess, GatewayClaimNames.FirstAccessCompletedValue);
                policy.RequireClaim(GatewayClaimNames.UserActive, GatewayClaimNames.ActiveValue);
                policy.RequireClaim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue);
            });

            options.AddPolicy(GatewayPolicies.TenantMember, policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(GatewayClaimNames.FirstAccess, GatewayClaimNames.FirstAccessCompletedValue);
                policy.RequireClaim(GatewayClaimNames.UserActive, GatewayClaimNames.ActiveValue);
                policy.RequireClaim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue);
                policy.RequireClaim(GatewayClaimNames.NormalizedTenantId);
                policy.Requirements.Add(new TenantClaimRequirement());
            });

            options.AddPolicy(GatewayPolicies.Admin, policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireRole("Suporte", "Sindico", "Porteiro");
                policy.RequireClaim(GatewayClaimNames.FirstAccess, GatewayClaimNames.FirstAccessCompletedValue);
                policy.RequireClaim(GatewayClaimNames.UserActive, GatewayClaimNames.ActiveValue);
                policy.RequireClaim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue);
            });

            options.AddPolicy(GatewayPolicies.TenancyAdmin, policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireRole("Suporte");
                policy.RequireClaim(GatewayClaimNames.FirstAccess, GatewayClaimNames.FirstAccessCompletedValue);
                policy.RequireClaim(GatewayClaimNames.UserActive, GatewayClaimNames.ActiveValue);
                policy.RequireClaim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue);
            });

            options.AddPolicy(GatewayPolicies.PasswordChange, policy =>
            {
                policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
                policy.RequireRole("Suporte", "Sindico", "Porteiro");
                policy.RequireClaim(GatewayClaimNames.FirstAccess, GatewayClaimNames.FirstAccessRequiredValue);
                policy.RequireClaim(GatewayClaimNames.UserActive, GatewayClaimNames.ActiveValue);
                policy.RequireClaim(GatewayClaimNames.TenantActive, GatewayClaimNames.ActiveValue);
            });
        });

        services.AddSingleton<IAuthorizationHandler, TenantClaimHandler>();
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantContext>());

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "GatewayYarp",
                Version = "v1",
                Description = "API Gateway para os microsservicos SaaS"
            });
        });

        services
            .AddOptions<IdentityServiceHealthCheckOptions>()
            .Bind(configuration.GetSection(IdentityServiceHealthCheckOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient(IdentityServiceHealthCheck.HttpClientName, (serviceProvider, client) =>
        {
            var healthCheckOptions = serviceProvider
                .GetRequiredService<IOptions<IdentityServiceHealthCheckOptions>>()
                .Value;
            client.Timeout = TimeSpan.FromSeconds(healthCheckOptions.TimeoutSeconds);
        });

        services
            .AddHealthChecks()
            .AddCheck("Gateway", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddCheck<IdentityServiceHealthCheck>("IdentityService", tags: ["ready"]);

        ValidateIdentityDestinationAddress(configuration);

        services
            .AddReverseProxy()
            .LoadFromConfig(configuration.GetSection("ReverseProxy"));

        return services;
    }

    private static void ValidateIdentityDestinationAddress(IConfiguration configuration)
    {
        const string addressKey = "ReverseProxy:Clusters:identity:Destinations:identity-api:Address";
        var address = configuration[addressKey];

        if (!Uri.TryCreate(address, UriKind.Absolute, out var destination) ||
            !(string.Equals(destination.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
              string.Equals(destination.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) ||
            string.IsNullOrWhiteSpace(destination.Host) ||
            !string.IsNullOrEmpty(destination.UserInfo))
        {
            throw new InvalidOperationException(
                $"Configuration '{addressKey}' must be an absolute HTTP or HTTPS URL without user information.");
        }
    }

    private static RsaSecurityKey ResolvePublicKey(
        JwtOptions options,
        IHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(options.PublicKeyFile))
            throw new InvalidOperationException("Jwt:PublicKeyFile is required.");

        var keyFile = Path.IsPathFullyQualified(options.PublicKeyFile)
            ? options.PublicKeyFile
            : Path.GetFullPath(options.PublicKeyFile, environment.ContentRootPath);

        if (!File.Exists(keyFile))
            throw new InvalidOperationException($"JWT public key file was not found: {keyFile}");

        var pem = File.ReadAllText(keyFile);
        if (string.IsNullOrWhiteSpace(pem))
            throw new InvalidOperationException("JWT public key file is empty.");
        if (pem.Contains("PRIVATE KEY", StringComparison.Ordinal))
            throw new InvalidOperationException("Gateway must be configured with a public key only.");

        var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
            if (rsa.KeySize < MinimumRsaKeySize)
                throw new InvalidOperationException($"JWT RSA key must be at least {MinimumRsaKeySize} bits.");

            return new RsaSecurityKey(rsa);
        }
        catch (CryptographicException exception)
        {
            rsa.Dispose();
            throw new InvalidOperationException("JWT public PEM key is invalid.", exception);
        }
        catch
        {
            rsa.Dispose();
            throw;
        }
    }
}
