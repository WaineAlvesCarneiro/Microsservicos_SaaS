using Identity.Integration.Tests.Commons;
using Identity.Infrastructure.Data;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Identity.Integration.Tests.Features;

public record AuthLoginRequest(string Username, string Password);

public class AuthIntegrationTests : BaseIntegrationTest
{
    public AuthIntegrationTests(CustomWebApplicationFactory<Program> factory) : base(factory) { }

    [Fact]
    public async Task LiveEndpoint_DoesNotRequireExternalDependencies()
    {
        using var response = await _client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_Senha_Incorreta_Deve_Retornar_Falha_De_Autorizacao()
    {
        var loginRequest = new AuthLoginRequest("Admin", "senhaErrada123");
        var response = await _client.PostAsJsonAsync("/Auth/login", loginRequest, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_Usuario_Inexistente_Deve_Retornar_Falha_De_Autorizacao()
    {
        var loginRequest = new AuthLoginRequest("usuario.inexistente", "12345");
        var response = await _client.PostAsJsonAsync("/Auth/login", loginRequest, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginRateLimit_UsesTrustedForwardedClientIp()
    {
        const string firstClientIp = "198.51.100.10";
        var loginRequest = new AuthLoginRequest("unknown-user", "invalid-password");

        for (var attempt = 0; attempt < 10; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/Auth/login")
            {
                Content = JsonContent.Create(loginRequest)
            };
            request.Headers.TryAddWithoutValidation("X-Forwarded-For", firstClientIp);

            using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        using (var blockedRequest = new HttpRequestMessage(HttpMethod.Post, "/Auth/login")
        {
            Content = JsonContent.Create(loginRequest)
        })
        {
            blockedRequest.Headers.TryAddWithoutValidation("X-Forwarded-For", firstClientIp);
            using var blockedResponse = await _client.SendAsync(blockedRequest, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.TooManyRequests, blockedResponse.StatusCode);
        }

        using var otherClientRequest = new HttpRequestMessage(HttpMethod.Post, "/Auth/login")
        {
            Content = JsonContent.Create(loginRequest)
        };
        otherClientRequest.Headers.TryAddWithoutValidation("X-Forwarded-For", "198.51.100.11");

        using var otherClientResponse = await _client.SendAsync(otherClientRequest, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, otherClientResponse.StatusCode);
    }

    [Fact]
    public async Task Get_Com_Jwt_Emitido_Antes_Da_Alteracao_De_TokenVersion_Deve_Retornar_Unauthorized()
    {
        var loginRequest = new AuthLoginRequest("Admin", "Test-only-password-123");
        var loginResponse = await _client.PostAsJsonAsync("/Auth/login", loginRequest, TestContext.Current.CancellationToken);
        loginResponse.EnsureSuccessStatusCode();

        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var accessToken = loginPayload.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        Assert.Equal(SecurityAlgorithms.RsaSha256, jwt.Header.Alg);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Subject));
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
        Assert.Contains(jwt.Claims, claim => claim.Type == "iat");
        Assert.Contains(jwt.Claims, claim => claim.Type == "tenant_id");
        Assert.Contains(jwt.Claims, claim => claim.Type == "role");
        Assert.Contains(jwt.Claims, claim => claim.Type == "token_version");
        Assert.DoesNotContain(jwt.Claims, claim => claim.Type is "TenancyId" or "tokenVersion");

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = dbContext.AuthUsers.Single(x => x.UserName == "Admin");
            user.TokenVersion++;
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/Tenancy");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
