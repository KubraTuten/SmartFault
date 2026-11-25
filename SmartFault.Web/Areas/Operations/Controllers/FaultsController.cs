using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Operations;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

[Area("Operations")]
[Authorize(Roles = "Operations")]
public class FaultsController : Controller
{
    private readonly IGeocodingService _geocoding;
    private readonly ICategoryApi _categoryApi;
    private readonly IFaultApi _faultApi;
    private readonly ITeamApi _teamApi;

    public FaultsController(
        IGeocodingService geocoding, ICategoryApi categoryApi, IFaultApi faultApi, ITeamApi teamApi)
    {
        _geocoding = geocoding;
        _categoryApi = categoryApi;
        _faultApi = faultApi;
        _teamApi = teamApi;
    }

    public async Task<IActionResult> Index(
        string? category, Priority? priority, FaultStatus? status, int page = 1)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new FaultListVm { Category = category, Priority = priority, Status = status });
        }

        // Arıza listesi SmartFault.Api üzerinden.
        var paged = await _faultApi.GetForOperationsAsync(token, category, priority, status, page, HttpContext.RequestAborted);

        // Kategoriler API'den. Ulaşılamazsa kayıt defteri yine açılır, açılır kutular boş kalır.
        var apiCategories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);
        var categories = (apiCategories ?? new List<CategoryApiModel>()).ToList();

        if (apiCategories is null)
        {
            TempData["FaultError"] = "Kategori listesi şu anda alınamadı; kategori filtresi ve düzenleme kutuları boş görünecek.";
        }

        // Assign Team / Edit modalleri için ekip listesi (API zaten Name'e göre sıralıyor).
        ViewBag.AllCategories = categories;
        ViewBag.AllTeams = (await _teamApi.GetAllAsync(token, HttpContext.RequestAborted))?.ToList() ?? new List<TeamApiModel>();

        if (paged is null)
        {
            TempData["FaultError"] = "Arıza listesi şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new FaultListVm
            {
                Category = category,
                Priority = priority,
                Status = status,
                Categories = categories.Select(c => c.Name).ToList()
            });
        }

        var vm = new FaultListVm
        {
            Faults = paged.Items,
            Category = category,
            Priority = priority,
            Status = status,
            Page = paged.Page,
            TotalPages = paged.TotalPages,
            Total = paged.TotalCount,
            Categories = categories.Select(c => c.Name).ToList()
        };

        return View(vm);
    }

    // Arıza detayını ve detay sayfasındaki dropdown verilerini yükler.
    // HasActiveWorkOrder FaultApiModel'in bir alanı — yalnızca GetById doldurur.
    public async Task<IActionResult> Details(string id, string? returnUrl = null, string? returnLabel = null)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _faultApi.GetByIdAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (result.Fault is not FaultApiModel fault)
        {
            TempData["FaultError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        // Kategoriler API'den; ulaşılamazsa detay sayfası yine açılır, düzenleme
        // modalindeki kategori kutusu boş kalır ve kullanıcı uyarılır.
        var apiCategories = await _categoryApi.GetAllAsync(HttpContext.RequestAborted);
        if (apiCategories is null)
        {
            TempData["FaultError"] = "Kategori listesi şu anda alınamadı; düzenleme kutusu boş görünecek.";
        }

        ViewBag.AllCategories = (apiCategories ?? new List<CategoryApiModel>()).ToList();
        // Ekip listesi ITeamApi üzerinden.
        ViewBag.AllTeams = (await _teamApi.GetAllAsync(token, HttpContext.RequestAborted))?.ToList() ?? new List<TeamApiModel>();
        ViewBag.HasActiveWorkOrder = fault.HasActiveWorkOrder;
        var validReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        ViewBag.ReturnUrl = validReturnUrl;
        ViewBag.ReturnLabel = validReturnUrl == null ? "Arıza Kayıtları" : (returnLabel ?? "Arıza Kayıtları");

        return View(fault);
    }

    // Arızaya ekip atar ve gerekiyorsa durumunu Assigned yapar — tüm mantık API'de.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTeam(string id, int teamId, string? returnUrl = null, string? returnLabel = null)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        var result = await _faultApi.AssignTeamAsync(token, id, teamId, HttpContext.RequestAborted);
        if (result.NotFound)
        {
            return NotFound();
        }

        TempData[result.Success ? "FaultSuccess" : "FaultError"] = result.Message;
        return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
    }

    // Kayıt API'de; geocoding kararı DB'siz olduğu için Web'de kaldı, bu yüzden mevcut kayıt
    // (eski adres/koordinat için) önce API'den okunur.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, int? categoryId, Priority priority, string address, string description, string? latitude = null, string? longitude = null, string? returnUrl = null, string? returnLabel = null)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(description))
        {
            TempData["FaultError"] = "Adres ve açıklama zorunludur.";
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        var current = await _faultApi.GetByIdAsync(token, id, HttpContext.RequestAborted);
        if (current.NotFound)
        {
            return NotFound();
        }

        if (current.Fault is not FaultApiModel existing)
        {
            TempData["FaultError"] = current.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        var oldLat = existing.Latitude;
        var oldLng = existing.Longitude;
        var addressChanged = !string.Equals(existing.Address, address, StringComparison.Ordinal);

        // Öncelik: koordinat elle değiştiyse o kullanılır; yoksa adres değiştiyse geocode edilir;
        // yoksa mevcut adres geocode edilir.
        var typedLat = ParseCoord(latitude);
        var typedLng = ParseCoord(longitude);
        var coordsInRange = typedLat is double tl && typedLng is double tn
            && tl is >= -90 and <= 90 && tn is >= -180 and <= 180;

        double? finalLat = oldLat;
        double? finalLng = oldLng;

        if (coordsInRange && (typedLat != oldLat || typedLng != oldLng))
        {
            finalLat = typedLat;
            finalLng = typedLng;
        }
        else if (addressChanged)
        {
            var geo = await _geocoding.GeocodeAsync(address, HttpContext.RequestAborted);
            finalLat = geo?.Latitude;
            finalLng = geo?.Longitude;
        }
        else if (oldLat is null || oldLng is null)
        {
            var geo = await _geocoding.GeocodeAsync(address, HttpContext.RequestAborted);
            if (geo != null)
            {
                finalLat = geo.Latitude;
                finalLng = geo.Longitude;
            }
        }

        // Kayıt ve konum-değişti denetim kaydı API'de — burada tekrarlanmaz.
        var result = await _faultApi.EditAsync(token, id, new EditFaultRequest
        {
            CategoryId = categoryId,
            Priority = priority,
            Address = address,
            Description = description,
            Latitude = finalLat,
            Longitude = finalLng
        }, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["FaultError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        TempData["FaultSuccess"] = $"{id} arızası güncellendi.";
        return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
    }

    // Modalden gelen ham koordinat metni her zaman "." ondalıklıdır; kültürden bağımsız parse edilir.
    private static double? ParseCoord(string? raw)
        => double.TryParse(raw, System.Globalization.NumberStyles.Float,
                           System.Globalization.CultureInfo.InvariantCulture, out var v)
            ? v
            : null;

    // Arızayı Resolved durumuna getirir ve müşteriye bildirim gönderir — kayıt,
    // bildirim ve denetim kaydı API'de.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(string id, string? returnUrl = null, string? returnLabel = null)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        var result = await _faultApi.ResolveAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["FaultError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
        }

        TempData["FaultSuccess"] = $"{id} arızası giderildi olarak işaretlendi.";
        return RedirectToAction(nameof(Details), new { id, returnUrl, returnLabel });
    }

    // AI analizinin önerisini kabul eder ve önerilen önceliği arızaya uygular —
    // kayıt API'de, bilerek bildirim/denetim yok.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptAi(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["FaultError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _faultApi.AcceptAiAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["FaultError"] = result.ErrorMessage;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
