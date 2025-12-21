using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace hh_analysis_frontend;

public sealed class JobOffersService
{
    private readonly ApiClient _apiClient;

    public JobOffersService(ApiClient apiClient)
    {
        _apiClient = apiClient ?? throw new System.ArgumentNullException(nameof(apiClient));
    }

    public async Task<IReadOnlyList<JobOffer>> GetJobOffersAsync(int skip = 0, int take = 50, CancellationToken cancellationToken = default)
    {
        var path = $"api/job-offers?skip={skip}&take={take}";
        var items = await _apiClient.GetJsonAsync<System.Collections.Generic.List<JobOffer>>(path, cancellationToken);
        return items ?? [];
    }

    public Task<JobOffer?> GetJobOfferAsync(System.Guid id, CancellationToken cancellationToken = default)
        => _apiClient.GetJsonAsync<JobOffer>($"api/job-offers/{id:D}", cancellationToken);

    public Task<JobOffer?> GetJobOfferByHhIdAsync(string hhId, CancellationToken cancellationToken = default)
    {
        var safe = System.Uri.EscapeDataString(hhId ?? string.Empty);
        return _apiClient.GetJsonAsync<JobOffer>($"api/job-offers/hh/{safe}", cancellationToken);
    }
}

