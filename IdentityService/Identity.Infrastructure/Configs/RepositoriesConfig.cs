using Identity.Domain.Interfaces;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Repositories;
using Identity.Infrastructure.Seed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Identity.Infrastructure.Configs;

public static class RepositoriesConfig
{
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IDatabaseSeedService, DatabaseSeedService>();
        services.TryAddScoped<IAuthUserRepository, AuthUserRepository>();
        services.TryAddScoped<ITenancyRepository, TenancyRepository>();
        services.TryAddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        return services;
    }
}
