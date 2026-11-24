using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Helpers;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Customer;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;
namespace SmartFault.Web.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize(Roles = "Customer")]
public class HomeController : Controller
{
    private readonly IOutageService _outages;
    private readonly IOutageApi _outageApi;
    private readonly INotificationApi _notificationApi;
    private readonly IFaultApi _faultApi;
    private readonly IProfileApi _profileApi;

    public HomeController(
        IOutageService outages, IOutageApi outageApi,
        INotificationApi notificationApi, IFaultApi faultApi, IProfileApi profileApi)
    {
        _outages = outages;
        _outageApi = outageApi;
        _notificationApi = notificationApi;
        _faultApi = faultApi;
        _profileApi = profileApi;
    }

    // Arıza listesi API üzerinden — FaultsController.Index ile aynı uç.
    public async Task<IActionResult> Index()
    {
        var userName = User.Identity?.Name ?? "Customer";

        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["DashboardError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new CustomerHomeVm { CustomerName = userName });
        }

        var mine = await _faultApi.GetAllAsync(token, HttpContext.RequestAborted);
        if (mine is null)
        {
            TempData["DashboardError"] = "Arıza kayıtlarınız şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new CustomerHomeVm { CustomerName = userName });
        }

        // Panelde yalnızca en yeni birkaç bildirim var; API'ye ulaşılamazsa sessizce boş gösterilir.
        var notificationsResult = await _notificationApi.GetAllAsync(token, 6, HttpContext.RequestAborted);

        // Sayıları ve listeyi SADECE kullanıcının kendi arızalarına göre hesaplıyoruz.
        return View(new CustomerHomeVm
        {
            CustomerName = userName,
            Total = mine.Count,
            Open = mine.Count(f => f.Status != FaultStatus.Resolved),
            Resolved = mine.Count(f => f.Status == FaultStatus.Resolved),
            MyFaults = mine.Take(3).ToList(),
            Notifications = notificationsResult?.Items ?? new List<NotificationApiModel>()
        });
    }

    public async Task<IActionResult> Notifications()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["NotificationError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<NotificationApiModel>());
        }

        var result = await _notificationApi.GetAllAsync(token, 50, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["NotificationError"] = "Bildirimler şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<NotificationApiModel>());
        }

        return View(result.Items);
    }

    // Planlı kesintiler müşteriye salt okunur; aktif/yaklaşan/geçmiş ayrımı takvimden hesaplanır.
    public async Task<IActionResult> Outages()
    {
        // _context.PlannedOutages değil, SmartFault.Api üzerinden.
        var apiOutages = await _outageApi.GetAllAsync(HttpContext.RequestAborted);

        if (apiOutages is null)
        {
            // "Kesinti yok" ile "veri alınamadı" karıştırılmaz: ikincisini sessizce ilkine indirgemek
            // müşteriye yanlışlıkla "güvendesiniz" izlenimi verirdi.
            TempData["OutageError"] = "Kesinti bilgisi şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new CustomerOutagesVm());
        }

        var outages = apiOutages;

        var now = DateTime.Now;
        var vm = new CustomerOutagesVm();

        foreach (var o in outages)
        {
            switch (_outages.Classify(o.Status, o.StartsOn, o.EndsOn, now))
            {
                case OutageBucket.Active: vm.Active.Add(o); break;
                case OutageBucket.Upcoming: vm.Upcoming.Add(o); break;
                case OutageBucket.Cancelled: vm.Cancelled.Add(o); break;
                default: vm.Completed.Add(o); break;
            }
        }

        vm.Active = vm.Active.OrderBy(o => o.EndsOn).ToList();
        vm.Upcoming = vm.Upcoming.OrderBy(o => o.StartsOn).ToList();
        // Geçmiş ve iptaller en yeniden eskiye; geçmiş listesi son 30 günle sınırlı
        // tutuluyor ki müşteri sayfası zamanla sonsuza kadar uzamasın.
        vm.Completed = vm.Completed
            .Where(o => o.EndsOn >= now.AddDays(-30))
            .OrderByDescending(o => o.EndsOn).ToList();
        vm.Cancelled = vm.Cancelled
            .Where(o => o.EndsOn >= now.AddDays(-30))
            .OrderByDescending(o => o.StartsOn).ToList();

        return View(vm);
    }

    // Profil bilgileri API üzerinden; kullanıcı JWT'deki UserId ile API tarafında çözülür.
    public async Task<IActionResult> Profile()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized();
        }

        var result = await _profileApi.GetAsync(token, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            // güvenlik açısından ve doğruluk açısından net biçimde NotFound dönüyoruz.
            return NotFound();
        }

        if (result.Result is not MyProfileApiModel profile)
        {
            TempData["ProfileError"] = result.ErrorMessage ?? "Profil bilgileri şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new MyProfileApiModel());
        }

        return View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(string name, string phone, string countryCode = "")
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(phone))
        {
            TempData["ProfileError"] = "Ad ve telefon zorunludur.";
            return RedirectToAction(nameof(Profile));
        }

        if (name.Length > InputLimits.Name)
        {
            TempData["ProfileError"] = $"Ad en fazla {InputLimits.Name} karakter olabilir.";
            return RedirectToAction(nameof(Profile));
        }

        // Telefon E.164'e normalize edilir; geçersiz veya aşırı uzun değer reddedilir.
        if (!PhoneNumber.TryNormalize(countryCode, phone, out var normalizedPhone, out var phoneError))
        {
            TempData["ProfileError"] = phoneError;
            return RedirectToAction(nameof(Profile));
        }

        var result = await _profileApi.EditAsync(token, new EditProfileRequest { Name = name, Phone = normalizedPhone }, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["ProfileError"] = result.ErrorMessage ?? "Profil güncellenemedi. Lütfen tekrar deneyin.";
            return RedirectToAction(nameof(Profile));
        }

        TempData["ProfileSuccess"] = "Profil güncellendi.";
        return RedirectToAction(nameof(Profile));
    }
}
