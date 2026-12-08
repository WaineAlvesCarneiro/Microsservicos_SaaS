using System.ComponentModel.DataAnnotations;
using GatewayYarp.API.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace GatewayYarp.Tests.Unit;

public sealed class OptionsAndConfigurationTests
{
    [Fact]
    public void GatewayOptions_RejectsInvalidPublicUrl()
    {
        var options = new GatewayOptions { PublicBaseUrl = "not-a-url" };

        var results = Validate(options);

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(GatewayOptions.PublicBaseUrl)));
    }

    [Fact]
    public void JwtOptions_RequiresIssuerAndAudience()
    {
        var results = Validate(new JwtOptions());

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(JwtOptions.Issuer)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(JwtOptions.Audience)));
    }

    [Fact]
    public void ObservabilityOptions_DisablesExportersByDefaultAndUsesBoundedExportTimeout()
    {
        var options = new ObservabilityOptions();

        Assert.False(options.Enabled);
        Assert.Equal(5000, options.ExportTimeoutMilliseconds);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void ObservabilityOptions_RejectsSamplingRatioOutsideRange(double ratio)
    {
        var results = Validate(new ObservabilityOptions { SamplingRatio = ratio });

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ObservabilityOptions.SamplingRatio)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100001)]
    public void SecurityOptions_RejectsInvalidRateLimit(int permitLimit)
    {
        var results = Validate(new SecurityOptions { RateLimitPermitLimit = permitLimit });

        Assert.Contains(results, result => result.MemberNames.Contains(nameof(SecurityOptions.RateLimitPermitLimit)));
    }

    [Fact]
    public void Configuration_BindsSecurityOptionsFromConfigurationSection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Security:RequestBodySizeBytes"] = "2048",
                ["Security:ResponseBodySizeBytes"] = "4096",
                ["Security:RateLimitPermitLimit"] = "12",
                ["Security:AllowedCorsOrigins:0"] = "https://example.test"
            })
            .Build();

        var options = configuration.GetSection(SecurityOptions.SectionName).Get<SecurityOptions>();

        Assert.NotNull(options);
        Assert.Equal(2048, options.RequestBodySizeBytes);
        Assert.Equal(4096, options.ResponseBodySizeBytes);
        Assert.Equal(12, options.RateLimitPermitLimit);
        Assert.Equal("https://example.test", Assert.Single(options.AllowedCorsOrigins));
    }

    [Fact]
    public void TenantContext_RejectsNonPositiveTenantAndCanBeCleared()
    {
        var context = new GatewayYarp.API.MultiTenancy.TenantContext();
        Assert.Throws<ArgumentOutOfRangeException>(() => context.SetTenant(0));
        context.SetTenant(91);
        Assert.Equal(91, context.TenantId);
        Assert.True(context.IsAuthenticated);

        context.ClearTenant();

        Assert.Null(context.TenantId);
        Assert.False(context.IsAuthenticated);
    }

    private static List<ValidationResult> Validate(object value)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), results, validateAllProperties: true);
        return results;
    }
}
