using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (CategoryApi ile aynı kalıp). */
public class TeamApi : ITeamApi
{
    private readonly HttpClient _http;
    private readonly ILogger<TeamApi> _logger;

    public TeamApi(HttpClient http, ILogger<TeamApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<TeamApiModel>?> GetAllAsync(string token, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/teams");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Ekip listesi API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<List<TeamApiModel>>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Ekip listesi API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }
}
