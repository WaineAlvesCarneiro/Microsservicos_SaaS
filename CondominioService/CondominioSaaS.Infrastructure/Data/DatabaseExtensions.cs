using CondominioSaaS.Application.Mappings;
using CondominioSaaS.Infrastructure.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public static class DatabaseExtensions
{
    public static async Task MigrateAndSeedDatabaseAsync(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<ApplicationDbContext>();
        var logger = services.GetRequiredService<ILoggerFactory>()
                     .CreateLogger("DatabaseMigration");
        var configuration = services.GetRequiredService<IConfiguration>();
        var adminUserName = configuration["AdminSettings:UserName"];

        if (string.IsNullOrWhiteSpace(adminUserName))
            throw new InvalidOperationException("Configure AdminSettings:UserName para criar o usuário inicial.");

        await context.Database.MigrateAsync();

        if (!await context.AuthUsers.AnyAsync(u => u.UserName == adminUserName))
        {
            var adminUser = configuration.ToEntityMigrateAndSeedDatabase();
            context.AuthUsers.Add(adminUser);
            await context.SaveChangesAsync();
            logger.LogInformation("Usuário administrador inicial criado com sucesso.");
        }
    }
}
