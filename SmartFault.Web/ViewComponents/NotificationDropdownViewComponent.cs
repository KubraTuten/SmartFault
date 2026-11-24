using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.ViewComponents;

// Bildirim menüsü — API üzerinden okur. "portal" yalnızca view için; çağıranın rolü zaten JWT'de.
public class NotificationDropdownViewComponent : ViewComponent
{
    private readonly INotificationApi _notificationApi;
    public NotificationDropdownViewComponent(INotificationApi notificationApi) => _notificationApi = notificationApi;

    public async Task<IViewComponentResult> InvokeAsync(string portal)
    {
        ViewData["Portal"] = portal;

        // Küçük ve sessiz bir widget: API'ye ulaşılamazsa hata bandı yerine boş/0 gösterilir.
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            ViewData["UnreadCount"] = 0;
            return View(new List<NotificationApiModel>());
        }

        var result = await _notificationApi.GetAllAsync(token, 20, HttpContext.RequestAborted);

        ViewData["UnreadCount"] = result?.UnreadCount ?? 0;
        return View(result?.Items ?? new List<NotificationApiModel>());
    }
}
