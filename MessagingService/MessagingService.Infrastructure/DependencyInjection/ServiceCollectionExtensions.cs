using MessagingService.Application.Interfaces;
using MessagingService.Application.UseCases.SendEmail;
using MessagingService.Domain.Constants;
using MessagingService.Infrastructure.Configuration;
using MessagingService.Infrastructure.Email;
using MessagingService.Infrastructure.Persistence;
using MessagingService.Infrastructure.RabbitMQ;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MessagingService.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMessagingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rabbitMq = new RabbitMqOptions
        {
            Host = configuration["RabbitMq:Host"] ?? string.Empty,
            Port = ReadPort(configuration["RabbitMq:Port"], 5672, "RabbitMq:Port"),
            UserName = configuration["RabbitMq:UserName"] ?? string.Empty,
            Password = configuration["RabbitMq:Password"] ?? string.Empty,
            QueueName = configuration["RabbitMq:QueueName"] ?? MessageQueues.Email,
            DeadLetterExchange = configuration["RabbitMq:DeadLetterExchange"] ?? "email.exchange",
            DeadLetterQueue = configuration["RabbitMq:DeadLetterQueue"] ?? MessageQueues.EmailError,
            PrefetchCount = ReadPrefetch(configuration["RabbitMq:PrefetchCount"])
        };
        if (string.IsNullOrWhiteSpace(rabbitMq.Host) ||
            string.IsNullOrWhiteSpace(rabbitMq.UserName) ||
            string.IsNullOrWhiteSpace(rabbitMq.Password) ||
            string.IsNullOrWhiteSpace(rabbitMq.QueueName) ||
            string.IsNullOrWhiteSpace(rabbitMq.DeadLetterExchange) ||
            string.IsNullOrWhiteSpace(rabbitMq.DeadLetterQueue))
            throw new InvalidOperationException("Configure RabbitMq host, credentials, queue and dead-letter settings.");

        var sqlServer = new SqlServerOptions
        {
            Host = configuration["SqlServer:Host"] ?? string.Empty,
            Database = configuration["SqlServer:Database"] ?? "Messaging_Db",
            UserName = configuration["SqlServer:UserName"] ?? string.Empty,
            Password = configuration["SqlServer:Password"] ?? string.Empty
        };
        if (string.IsNullOrWhiteSpace(sqlServer.Host) ||
            string.IsNullOrWhiteSpace(sqlServer.Database) ||
            string.IsNullOrWhiteSpace(sqlServer.UserName) ||
            string.IsNullOrWhiteSpace(sqlServer.Password))
            throw new InvalidOperationException("Configure SqlServer:Host, Database, UserName and Password.");

        var connectionString = new SqlConnectionStringBuilder
        {
            DataSource = sqlServer.Host,
            InitialCatalog = sqlServer.Database,
            UserID = sqlServer.UserName,
            Password = sqlServer.Password,
            Encrypt = false,
            TrustServerCertificate = true,
            MultipleActiveResultSets = true
        }.ConnectionString;

        if (!Uri.TryCreate(configuration["IdentityService:BaseUrl"], UriKind.Absolute, out var identityBaseUrl) ||
            identityBaseUrl.Scheme is not ("http" or "https") ||
            string.IsNullOrWhiteSpace(configuration["IdentityService:ApiKey"]))
            throw new InvalidOperationException("Configure IdentityService:BaseUrl and IdentityService:ApiKey.");

        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(rabbitMq));
        services.AddSingleton(new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }));
        services.AddSingleton<ITenancySmtpSettingsProvider, IdentitySmtpSettingsClient>();
        services.AddDbContext<MessagingDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton<RabbitMqConnectionFactory>();
        services.AddSingleton<IMessageConsumer, EmailQueueConsumer>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<INotificationLogRepository, NotificationLogRepository>();
        services.AddScoped<SendEmailValidator>();
        services.AddScoped<SendEmailHandler>();

        return services;
    }

    private static int ReadPort(string? value, int defaultValue, string key)
    {
        if (string.IsNullOrWhiteSpace(value))
            return defaultValue;

        if (int.TryParse(value, out var port) && port is >= 1 and <= 65535)
            return port;

        throw new InvalidOperationException($"Configure a valid port for {key}.");
    }

    private static ushort ReadPrefetch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 1;

        if (ushort.TryParse(value, out var prefetch) && prefetch > 0)
            return prefetch;

        throw new InvalidOperationException("Configure RabbitMq:PrefetchCount between 1 and 65535.");
    }

}
