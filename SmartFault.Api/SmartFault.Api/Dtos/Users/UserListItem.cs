namespace SmartFault.Api.Dtos;

// GET /api/users liste satırı. Hassas alanlar yok; Role metin olarak gider.
public class UserListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public bool Active { get; set; }
    public DateTime? EmailConfirmedOn { get; set; }
    public DateTime? LastActive { get; set; }
}

// GET /api/users sayfalı yanıtı.
public class PagedUsersResponse
{
    public List<UserListItem> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}
