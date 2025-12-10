using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace hh_analysis_frontend;

public class JobOffersService
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public JobOffersService(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5110/")
        };
    }

    public async Task<IReadOnlyList<JobOffer>> GetJobOffersAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default)
    {
        var path = $"api/job-offers?skip={skip}&take={take}";

        using var response = await _httpClient.GetAsync(path, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var items = await JsonSerializer.DeserializeAsync<List<JobOffer>>(stream, _jsonOptions, cancellationToken);

        return items ?? [];
    }
}

