using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

/* Tipli HttpClient. BaseAddress ve Timeout Program.cs'te yapılandırılır
   (LogsApi/EmployeeApi ile aynı kalıp). */
public class SearchApi : ISearchApi
{
    private readonly HttpClient _http;
    private readonly ILogger<SearchApi> _logger;

    public SearchApi(HttpClient http, ILogger<SearchApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<SearchResultsApiModel?> SearchAsync(string token, string q, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/search?q={Uri.EscapeDataString(q)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Arama API'sinden beklenmeyen durum kodu döndü: {StatusCode}", response.StatusCode);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<SearchResultsApiModel>(cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Arama API'sine ulaşılamadı. BaseAddress={BaseAddress}", _http.BaseAddress);
            return null;
        }
    }
}
