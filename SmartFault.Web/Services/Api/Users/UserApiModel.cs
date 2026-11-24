using System.Text.Json.Serialization;
using SmartFault.Web.Models.Enums;

namespace SmartFault.Web.Services.Api;

// GET /api/users yanıtındaki tek bir liste satırı — Role metin olarak gelir
// ("Operations" gibi), Web enum'una çevrilir.
public class UserListItemApiModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public Role Role { get; set; }

    public bool Active { get; set; }
    public DateTime? EmailConfirmedOn { get; set; }
    public DateTime? LastActive { get; set; }
}

// GET /api/users sayfalı yanıtı.
public class PagedUsersApiModel
{
    public List<UserListItemApiModel> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}
