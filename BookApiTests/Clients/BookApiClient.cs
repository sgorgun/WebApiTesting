using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookApiTests.Configuration;
using BookApiTests.Models;
using Microsoft.Extensions.Logging;

namespace BookApiTests.Clients;

public class BookApiClient : IBookApiClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly ApiSettings _settings;
    private readonly ILogger<BookApiClient> _logger;

    public BookApiClient(HttpClient httpClient, ApiSettings settings, ExecutionSettings execution, IAuthClient authClient, ILogger<BookApiClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings;
        _logger = logger;
        _httpClient.BaseAddress ??= new Uri(settings.BaseUrl);
    }

    public async Task<(HttpStatusCode Status, Book? Book)> CreateBookAsync(CreateBookModel request)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, _settings.BooksEndpoint)
        {
            Content = JsonContent.Create(request, options: SerializerOptions)
        };

        var response = await _httpClient.SendAsync(httpRequest);
        var book = await DeserializeAsync<Book>(response);
        return (response.StatusCode, book);
    }

    public async Task<(HttpStatusCode Status, List<Book>? Books)> GetBooksAsync(int? skip = null, int? take = null)
    {
        var url = $"{_settings.BooksEndpoint}";
        if (skip.HasValue || take.HasValue)
        {
            var query = new List<string>();
            if (skip.HasValue) query.Add($"Skip={skip}");
            if (take.HasValue) query.Add($"Take={take}");
            url = $"{url}?{string.Join("&", query)}";
        }

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        var response = await _httpClient.SendAsync(request);
        var books = await DeserializeAsync<List<Book>>(response);
        return (response.StatusCode, books);
    }

    public async Task<(HttpStatusCode Status, Book? Book)> GetBookAsync(Guid id)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"{_settings.BooksEndpoint}/{id}");
        var response = await _httpClient.SendAsync(request);
        var book = await DeserializeAsync<Book>(response);
        return (response.StatusCode, book);
    }

    public async Task<HttpStatusCode> UpdateBookAsync(Guid id, CreateBookModel request)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Put, $"{_settings.BooksEndpoint}/{id}")
        {
            Content = JsonContent.Create(request, options: SerializerOptions)
        };

        var response = await _httpClient.SendAsync(httpRequest);
        return response.StatusCode;
    }

    public async Task<HttpStatusCode> DeleteBookAsync(Guid id)
    {
        var request = new HttpRequestMessage(HttpMethod.Delete, $"{_settings.BooksEndpoint}/{id}");
        var response = await _httpClient.SendAsync(request);
        return response.StatusCode;
    }

    private async Task<T?> DeserializeAsync<T>(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(SerializerOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to deserialize response body for {Type}. Raw: {Body}", typeof(T).Name,
                await response.Content.ReadAsStringAsync());
            return default;
        }
    }
}

