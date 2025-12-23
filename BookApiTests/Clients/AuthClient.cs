using System.Net.Http.Headers;
using System.Text.Json;
using BookApiTests.Configuration;
using Microsoft.Extensions.Logging;

namespace BookApiTests.Clients;

public class AuthClient : IAuthClient
{
    private readonly HttpClient _httpClient;
    private readonly ApiSettings _settings;
    private readonly ILogger<AuthClient> _logger;
    private string? _cachedToken;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public AuthClient(HttpClient httpClient, ApiSettings settings, ILogger<AuthClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings;
        _logger = logger;
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        if (string.IsNullOrWhiteSpace(_settings.ClientId) ||
            string.IsNullOrWhiteSpace(_settings.ClientSecret) ||
            string.IsNullOrWhiteSpace(_settings.TokenUrl))
        {
            _logger.LogWarning("Skipping auth token retrieval because client credentials are not configured.");
            return null;
        }

        if (!string.IsNullOrWhiteSpace(_cachedToken) && DateTimeOffset.UtcNow < _expiresAt)
        {
            return _cachedToken;
        }

        var form = new Dictionary<string, string>
        {
            ["client_id"] = _settings.ClientId,
            ["client_secret"] = _settings.ClientSecret,
            ["scope"] = _settings.Scope,
            ["grant_type"] = string.IsNullOrWhiteSpace(_settings.GrantType) ? "client_credentials" : _settings.GrantType
        };

        var response = await _httpClient.PostAsync(_settings.TokenUrl, new FormUrlEncodedContent(form));
        var content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Token request failed with status {Status}. Body: {Body}", response.StatusCode, content);
            return null;
        }

        using var document = JsonDocument.Parse(content);
        if (!document.RootElement.TryGetProperty("access_token", out var tokenElement))
        {
            _logger.LogError("Token response does not contain access_token. Body: {Body}", content);
            return null;
        }

        _cachedToken = tokenElement.GetString();
        if (document.RootElement.TryGetProperty("expires_in", out var expiresInElement) &&
            expiresInElement.TryGetInt64(out var expiresInSeconds))
        {
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresInSeconds - 30);
        }

        return _cachedToken;
    }

    public async Task AttachBearerAsync(HttpRequestMessage request)
    {
        var token = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}

