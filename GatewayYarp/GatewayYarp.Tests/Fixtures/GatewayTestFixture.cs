using Xunit;

namespace GatewayYarp.Tests.Fixtures;

public sealed class GatewayTestFixture : IAsyncLifetime
{
    internal IdentityStubServer Identity { get; private set; } = null!;
    internal GatewayWebApplicationFactory Gateway { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Identity = await IdentityStubServer.StartAsync();
        Gateway = new GatewayWebApplicationFactory(Identity.Address);
        Client = Gateway.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        Gateway.Dispose();
        await Identity.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class GatewayTestCollection : ICollectionFixture<GatewayTestFixture>
{
    public const string Name = "Gateway integration tests";
}
