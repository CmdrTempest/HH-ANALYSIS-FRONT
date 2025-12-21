using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace hh_analysis_frontend;

public sealed class ApiClient
{
    private readonly HttpClient _httpClient;
    private string _baseUrl = ApiBaseUrlStore.DefaultBaseUrl;
    private AuthSession? _session;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public ApiClient(string? baseUrl = null, AuthSession? session = null, HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
        SetBaseUrl(baseUrl ?? ApiBaseUrlStore.DefaultBaseUrl);
        _session = session;
    }

    public void SetBaseUrl(string baseUrl)
    {
        if (!ApiBaseUrlStore.TryNormalize(baseUrl, out var normalized, out var error))
        {
            throw new ArgumentException(error ?? "Invalid base URL", nameof(baseUrl));
        }

        _baseUrl = normalized;
    }

    public void SetSession(AuthSession? session)
    {
        _session = session;
    }

    public AuthSession? GetSession() => _session;

    public Task<T?> GetJsonAsync<T>(string path, CancellationToken cancellationToken = default)
        => SendForJsonAsync<T>(HttpMethod.Get, path, body: null, cancellationToken);

    public Task<string?> GetStringAsync(string path, CancellationToken cancellationToken = default)
        => SendForStringAsync(HttpMethod.Get, path, body: null, cancellationToken);

    public Task<TResponse?> PostJsonAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken = default)
        => SendForJsonAsync<TResponse>(HttpMethod.Post, path, body, cancellationToken);

    public Task PostJsonAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default)
        => SendForNoContentAsync(HttpMethod.Post, path, body, cancellationToken);

    public Task PostAsync(string path, CancellationToken cancellationToken = default)
        => SendForNoContentAsync(HttpMethod.Post, path, body: null, cancellationToken);

    private async Task<T?> SendForJsonAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(method, path, body, cancellationToken);
        var raw = await ReadStringAsync(response, cancellationToken);

        if (string.IsNullOrWhiteSpace(raw))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(raw, _jsonOptions);
    }

    private async Task<string?> SendForStringAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(method, path, body, cancellationToken);
        return await ReadStringAsync(response, cancellationToken);
    }

    private async Task SendForNoContentAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(method, path, body, cancellationToken);
        // no-op, SendAsync already ensures success
        _ = response;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, BuildUri(path));

        request.Headers.Accept.Clear();
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var session = _session;
        if (session != null && !session.IsExpired(DateTimeOffset.UtcNow) && !string.IsNullOrWhiteSpace(session.AccessToken))
        {
            var scheme = string.IsNullOrWhiteSpace(session.TokenType) ? "Bearer" : session.TokenType;
            request.Headers.Authorization = new AuthenticationHeaderValue(scheme, session.AccessToken);
        }

        if (body != null)
        {
            var json = JsonSerializer.Serialize(body, _jsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            var message = await SafeReadErrorAsync(response, cancellationToken);
            response.Dispose();
            throw new ApiAuthException(response.StatusCode, message);
        }

        if (!response.IsSuccessStatusCode)
        {
            var message = await SafeReadErrorAsync(response, cancellationToken);
            response.Dispose();
            throw new HttpRequestException(
                message ?? $"Request failed ({(int)response.StatusCode} {response.StatusCode})",
                inner: null,
                statusCode: response.StatusCode);
        }

        return response;
    }

    private Uri BuildUri(string path)
    {
        var p = (path ?? string.Empty).TrimStart('/');
        return new Uri(new Uri(_baseUrl, UriKind.Absolute), p);
    }

    private static async Task<string?> ReadStringAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string?> SafeReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await ReadStringAsync(response, cancellationToken);
        if (!string.IsNullOrWhiteSpace(body))
        {
            return body;
        }

        return response.ReasonPhrase;
    }
}


