using Identity.Domain.Interfaces;
using Identity.Infrastructure.Messaging;
using Identity.Infrastructure.Messaging.Configurations;
using Identity.Infrastructure.ServicesJWT;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Infrastructure.Configs;

public static class InfrastructureConfig
{
    public static IServiceCollection AddRabbitMQEmailTokenServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RabbitMqSettings>()
            .Bind(configuration.GetSection("RabbitMq"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<RabbitMQService>();
        services.AddScoped<IMensageriaService, OutboxMessageService>();
        services.AddSingleton<TokenService>();
        services.AddScoped<RefreshTokenService>();

        return services;
    }
}
