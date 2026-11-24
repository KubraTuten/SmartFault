using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Operations;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;


// Planlı kesinti listeleme/oluşturma/düzenleme/iptal ve saha ekibi görevlendirme.
// Fault/WorkOrder akışından bağımsızdır; müşteri oluşturamaz.

[Area("Operations")]
[Authorize(Roles = "Operations")]
public class OutagesController : Controller
{
    private readonly IOutageService _outages;
    private readonly IOutageApi _outageApi;
    private readonly ITeamApi _teamApi;

    public OutagesController(
        IOutageService outages,
        IOutageApi outageApi,
        ITeamApi teamApi)
    {
        _outages = outages;
        _outageApi = outageApi;
        _teamApi = teamApi;
    }

    public async Task<IActionResult> Index(string? q, OutageStatus? status, int page = 1)
    {
        // Kimliği doğrulanmış her oturumun bir Bearer token'ı olmalı; yine de
        // eksikse API'yi anlamsızca çağırmak yerine erken çıkılır.
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<OutageRowVm>());
        }

        var paged = await _outageApi.GetForOperationsAsync(token, q, status, page, HttpContext.RequestAborted);
        var teams = await _teamApi.GetAllAsync(token, HttpContext.RequestAborted);

        ViewData["Query"] = q;
        ViewData["SelectedStatus"] = status;
        // View bu ViewBag'i "as List<TeamApiModel>" ile okuyor; dönüş tipi zaten List<T>.
        ViewBag.Teams = teams ?? new List<TeamApiModel>();

        if (paged is null)
        {
            // Kesinti listesi alınamadıysa sayfa boş ama TUTARLI görünür —
            // ekip listesi alınabildiyse yine de gösterilir.
            TempData["OutageError"] = "Kesinti listesi şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            ViewData["TotalCount"] = 0;
            ViewData["Page"] = 1;
            ViewData["TotalPages"] = 1;
            return View(new List<OutageRowVm>());
        }

        if (teams is null)
        {
            TempData["OutageError"] = "Ekip listesi şu anda alınamıyor; ekip atama kutusu boş görünecek.";
        }

        var now = DateTime.Now;
        var rows = paged.Items.Select(o => new OutageRowVm
        {
            Outage = o,
            Bucket = _outages.Classify(o.Status, o.StartsOn, o.EndsOn, now),
            ActiveAssignments = o.Assignments.Where(a => a.EndedOn == null)
                                             .OrderBy(a => a.AssignedOn).ToList(),
            PastAssignments = o.Assignments.Where(a => a.EndedOn != null)
                                           .OrderByDescending(a => a.EndedOn).ToList()
        }).ToList();

        ViewData["TotalCount"] = paged.TotalCount;
        ViewData["Page"] = paged.Page;
        ViewData["TotalPages"] = paged.TotalPages;

        return View(rows);
    }

    // Doğrulama API'de, burada tekrarlanmıyor.

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string area, DateTime startsOn, DateTime endsOn,
        string publicDescription, string? internalNote)
    {
        // Id üretimi, kayıt, müşteri duyurusu ve denetim kaydının hepsi API'de; Web tekrarlamaz.
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.CreateAsync(
            token, area, startsOn, endsOn, publicDescription, internalNote, HttpContext.RequestAborted);

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["OutageSuccess"] = $"{result.Area} için {result.Id} planlı kesintisi oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, string area, DateTime startsOn, DateTime endsOn,
        string publicDescription, string? internalNote, OutageStatus status)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.EditAsync(
            token, id, area, startsOn, endsOn, publicDescription, internalNote, status, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["OutageSuccess"] = $"{result.Id} planlı kesintisi güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // İptal, silme değildir: kayıt korunur, müşteri "Cancelled" olarak görür ve
    // açık saha görevleri kapatılır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string id, string reason)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.CancelAsync(token, id, reason, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["OutageSuccess"] = $"{result.Id} planlı kesintisi iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    // Kalıcı silme yalnızca hatalı kayıt düzeltmesi içindir. Duyurulmuş bir
    // kesintiyi geri almanın doğru yolu Cancel'dır (müşteri iptali görebilmeli).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.DeleteAsync(token, id, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["OutageSuccess"] = $"{result.Id} planlı kesintisi silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTeam(string id, int teamId)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.AssignTeamAsync(token, id, teamId, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["OutageSuccess"] = $"{result.TeamName}, {result.OutageId} kesintisine atandı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndAssignment(int assignmentId)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.EndAssignmentAsync(token, assignmentId, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        TempData["OutageSuccess"] = $"{result.TeamName}, {result.OutageId} kesintisinden kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }
}
