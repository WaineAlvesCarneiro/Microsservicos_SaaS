using System.Net.Http.Json;
using MessagingService.Application.Interfaces;
using MessagingService.Application.Models;
using Microsoft.Extensions.Configuration;

namespace MessagingService.Infrastructure.Email;

public sealed class IdentitySmtpSettingsClient(
    HttpClient httpClient,
    IConfiguration configuration) : ITenancySmtpSettingsProvider
{
    private readonly string _baseUrl = configuration["IdentityService:BaseUrl"]?.TrimEnd('/')
        ?? throw new InvalidOperationException("Configure IdentityService:BaseUrl.");
    private readonly string _apiKey = configuration["IdentityService:ApiKey"]
        ?? throw new InvalidOperationException("Configure IdentityService:ApiKey.");

    public async Task<TenancySmtpSettings?> GetAsync(long tenancyId, CancellationToken cancellationToken = default)
    {
        if (tenancyId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tenancyId));

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/internal/tenancies/{tenancyId}/smtp");
        request.Headers.Add("X-Messaging-Api-Key", _apiKey);

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TenancySmtpSettings>(cancellationToken: cancellationToken)
            ?? throw new InvalidDataException("IdentityService returned an empty SMTP configuration response.");
    }
}
