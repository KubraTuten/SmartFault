using System.Net.Http.Json;
using System.Text.Json;

namespace SmartFault.Web.Services.Api;

// Tipli HttpClient. Dış çağrılar try/catch içinde; hata loglanır ve metot null döner.
public class CategoryApi : ICategoryApi
{
    private readonly HttpClient _http;
    private readonly ILogger<CategoryApi> _logger;

    public CategoryApi(HttpClient http, ILogger<CategoryApi> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CategoryApiModel>?> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            // BaseAddress sonundaki '/' garanti olduğu için yol göreli verilir.
            var categories = await _http.GetFromJsonAsync<List<CategoryApiModel>>("api/categories", ct);
            return categories ?? new List<CategoryApiModel>();
        }
        // Kullanıcı sayfayı terk ettiyse bu bir hata değildir — yukarı bırakılır.
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            _logger.LogError(ex, "Kategori listesi SmartFault.Api'den alinamadi. BaseAddress={BaseAddress}",
                _http.BaseAddress);
            return null;
        }
    }
}
