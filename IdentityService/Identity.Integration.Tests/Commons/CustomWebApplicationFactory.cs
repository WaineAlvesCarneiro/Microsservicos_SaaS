using Identity.Infrastructure.Data;
using Identity.Integration.Tests.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Security.Cryptography;

namespace Identity.Integration.Tests.Commons;

public class CustomWebApplicationFactory<TProgram> : WebApplicationFactory<TProgram> where TProgram : class
{
    private static readonly (string PrivateKeyFile, string PublicKeyFile) TestKeyFiles = CreateTestKeyFiles();
    private static readonly string PrivateKeyFile = TestKeyFiles.PrivateKeyFile;
    private static readonly string PublicKeyFile = TestKeyFiles.PublicKeyFile;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:PrivateKeyFile", PrivateKeyFile);
        builder.UseSetting("Jwt:PublicKeyFile", PublicKeyFile);
        builder.UseSetting("Jwt:Issuer", "Identity.API");
        builder.UseSetting("Jwt:Audience", "Identity.API");
        builder.ConfigureAppConfiguration((_, configuration) => 
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:PrivateKeyFile"] = PrivateKeyFile,
                ["Jwt:PublicKeyFile"] = PublicKeyFile,
                ["Jwt:Issuer"] = "Identity.API",
                ["Jwt:Audience"] = "Identity.API",
                ["ForwardedHeaders:KnownNetworks:0"] = "127.0.0.0/8",

                ["RabbitMq:Host"] = "localhost",
                ["RabbitMq:UserName"] = "test-user",
                ["RabbitMq:Password"] = "test-password",

                ["SqlServer:Host"] = "fake-server",
                ["SqlServer:Database"] = "fake-db",
                ["SqlServer:UserName"] = "fake-user",
                ["SqlServer:Password"] = "fake-password"
            }));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
            services.RemoveAll(typeof(ApplicationDbContext));
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase("InMemoryDbForTesting"));

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureDeleted();
            db.Database.EnsureCreated();
            SeedData.Initialize(db);
        });
    }

    private static (string PrivateKeyFile, string PublicKeyFile) CreateTestKeyFiles()
    {
        using var rsa = RSA.Create(2048);
        var directory = Path.Combine(Path.GetTempPath(), $"identity-rs256-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var privateKeyFile = Path.Combine(directory, "private.pem");
        var publicKeyFile = Path.Combine(directory, "public.pem");
        File.WriteAllText(privateKeyFile, rsa.ExportPkcs8PrivateKeyPem());
        File.WriteAllText(publicKeyFile, rsa.ExportSubjectPublicKeyInfoPem());
        return (privateKeyFile, publicKeyFile);
    }
}
