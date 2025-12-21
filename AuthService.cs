using System;
using System.Threading;
using System.Threading.Tasks;

namespace hh_analysis_frontend;

public sealed class AuthService
{
    private readonly ApiClient _apiClient;

    public AuthService(ApiClient apiClient)
    {
        _apiClient = apiClient ?? throw new ArgumentNullException(nameof(apiClient));
    }

    private sealed record LoginRequest(string Email, string Password);
    private sealed record RegisterRequest(string Email, string Password);

    public async Task<AuthSession> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var request = new LoginRequest(email, password);
        var session = await _apiClient.PostJsonAsync<LoginRequest, AuthSession>("auth/login", request, cancellationToken);

        if (session == null || string.IsNullOrWhiteSpace(session.AccessToken))
        {
            throw new InvalidOperationException("Login response did not include an access token.");
        }

        return session;
    }

    public Task<AuthSession?> RegisterAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var request = new RegisterRequest(email, password);
        return _apiClient.PostJsonAsync<RegisterRequest, AuthSession?>("auth/register", request, cancellationToken);
    }

    public Task<string?> GetMeRawAsync(CancellationToken cancellationToken = default)
        => _apiClient.GetStringAsync("api/me", cancellationToken);
}


