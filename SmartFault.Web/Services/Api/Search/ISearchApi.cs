namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki global arama uç noktasına erişim. Salt okunur.
public interface ISearchApi
{
    Task<SearchResultsApiModel?> SearchAsync(string token, string q, CancellationToken ct = default);
}
