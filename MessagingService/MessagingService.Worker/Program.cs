using MessagingService.Infrastructure.DependencyInjection;
using MessagingService.Worker.Configuration;
using MessagingService.Worker.HostedServices;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddDockerSecretFiles();
builder.Services.AddMessagingInfrastructure(builder.Configuration);
builder.Services.AddHostedService<MessagingDatabaseHostedService>();
builder.Services.AddHostedService<RabbitMqHostedService>();

var host = builder.Build();
await host.RunAsync();
