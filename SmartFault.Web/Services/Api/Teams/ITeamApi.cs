namespace SmartFault.Web.Services.Api;

// SmartFault.Api üzerindeki ekip uç noktalarına erişim.
public interface ITeamApi
{
    // Bearer token parametre olarak geçirilir; null = API'ye ulaşılamadı.
    Task<IReadOnlyList<TeamApiModel>?> GetAllAsync(string token, CancellationToken ct = default);
}
