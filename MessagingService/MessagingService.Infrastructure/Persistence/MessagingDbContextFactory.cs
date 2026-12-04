using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace MessagingService.Infrastructure.Persistence;

public sealed class MessagingDbContextFactory
    : IDesignTimeDbContextFactory<MessagingDbContext>
{
    public MessagingDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(
                Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "../MessagingService.Worker"))
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets("dotnet-MessagingService.Worker-78e1861f-622c-455f-a806-97cbac2ccb46")
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            new SqlConnectionStringBuilder
            {
                DataSource = configuration["SqlServer:Host"],
                InitialCatalog = configuration["SqlServer:Database"],
                UserID = configuration["SqlServer:UserName"],
                Password = configuration["SqlServer:Password"],
                Encrypt = false,
                TrustServerCertificate = true
            }
            .ConnectionString;

        var options =
            new DbContextOptionsBuilder<MessagingDbContext>()
                .UseSqlServer(connectionString)
                .Options;

        return new MessagingDbContext(options);
    }
}