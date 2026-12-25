using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Field;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Field.Controllers;

[Area("Field")]
[Authorize(Roles = "Field")]
public class TasksController : Controller
{
    private readonly IFieldWorkOrderApi _fieldWorkOrderApi;
    private readonly IFaultPhotoService _photos;

    public TasksController(IFieldWorkOrderApi fieldWorkOrderApi, IFaultPhotoService photos)
    {
        _fieldWorkOrderApi = fieldWorkOrderApi;
        _photos = photos;
    }

    // Liste API üzerinden; Employee kaydı bulunamazsa (401) Login'e yönlendirilir.
    public async Task<IActionResult> Index()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.GetAllAsync(token, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.Result is null)
        {
            TempData["TaskError"] = result.ErrorMessage;
            ViewData["TeamName"] = "";
            return View(new List<FieldWorkOrderListItemApiModel>());
        }

        ViewData["TeamName"] = result.Result.TeamName;
        return View(result.Result.Items);
    }

    // Detay tek çağrıda gelir: iş emri + arıza + günlük notları + rol.
    public async Task<IActionResult> Details(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.GetDetailsAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (result.Detail is null)
        {
            TempData["TaskError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var detail = result.Detail;
        return View(new TaskDetailVm
        {
            Order = detail.Order,
            Fault = detail.Fault,
            MyRole = detail.MyRole,
            // Yalnızca hâlâ aktif atamalar sağdaki "Bu İşteki Ekipler" listesinde görünür.
            ActiveAssignments = detail.Order.Assignments.Where(a => a.EndedOn == null)
                                                        .OrderBy(a => a.Role).ThenBy(a => a.AssignedOn).ToList(),
            Notes = detail.Notes
        });
    }

    // Sayfalı liste SmartFault.Api üzerinden (bkz. IFieldWorkOrderApi.GetCompletedAsync).
    public async Task<IActionResult> Completed(int page = 1)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.GetCompletedAsync(token, page, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.Result is null)
        {
            TempData["TaskError"] = result.ErrorMessage;
            return View(new List<FieldWorkOrderListItemApiModel>());
        }

        ViewData["Page"] = result.Result.Page;
        ViewData["TotalPages"] = result.Result.TotalPages;

        return View(result.Result.Items);
    }

    // Operations'ın LogMaterials'ından farklı olarak tek bir malzeme eklenir, virgülle bölünmez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMaterial(string id, string material)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.AddMaterialAsync(token, id, material, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // Kabul, merdivenin ilk tıklaması değil ayrı bir eylem — reddetme ile birlikte sunulabilsin diye.
    // Başarıda mesaj gösterilmez; yalnızca iş kuralı ihlalinde TaskError set edilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.AcceptAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // Reddetme yalnızca iş başlamadan (Assigned/Accepted) mümkün; doğrulama API'de.
    // Arıza yeniden görevlendirilmek üzere serbest bırakılır ve Operations'a haber verilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(string id, WorkOrderRejectionReason reason, string note)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.RejectAsync(token, id, reason, note, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["TaskError"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // Beklemeye alma: iş sürüyor ama devam edilemiyor (malzeme, izin, erişim...).
    // Arıza durumu değişmez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hold(string id, WorkOrderHoldReason reason, string? note)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.HoldAsync(token, id, reason, note, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resume(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.ResumeAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // Merdiven yalnızca kabul edilmiş işlerde ilerler.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceStatus(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.AdvanceStatusAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNote(string id, string note, List<IFormFile>? photos)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }

        var result = await _fieldWorkOrderApi.SaveNoteAsync(token, id, note, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        if (result.NotFound)
        {
            return NotFound();
        }
        if (!result.Success)
        {
            TempData["TaskError"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        if (photos is { Count: > 0 })
        {
            var photoError = await AddFieldPhotosAsync(token, id, photos);
            if (photoError is not null)
            {
                // Not bu noktada kaydedilmiş olabilir; kullanıcı neyin kaydedilip neyin kaydedilmediğini bilmeli.
                TempData["TaskError"] = string.IsNullOrWhiteSpace(note)
                    ? $"Fotoğraflar yüklenemedi: {photoError}"
                    : $"Not kaydedildi ancak fotoğraflar yüklenemedi: {photoError}";
            }
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // Dosyalar işin arızasının klasörüne yazılır, sonra adresler API'ye bildirilir.
    // API kaydı başarısız olursa yalnızca bu istekte yazılan dosyalar silinir.
    // Başarıda null, aksi hâlde yalnızca gerekçe döner (ön eki çağıran ekler).
    private async Task<string?> AddFieldPhotosAsync(string token, string id, IReadOnlyList<IFormFile> photos)
    {
        // Yetki kontrolü de bu çağrıda: başka ekibin işi NotFound döner.
        var detail = await _fieldWorkOrderApi.GetDetailsAsync(token, id, HttpContext.RequestAborted);
        if (detail.Detail is null)
        {
            return detail.ErrorMessage ?? "Görev bilgisi alınamadı.";
        }

        var faultId = detail.Detail.Order.FaultId;
        var saved = await _photos.SaveAsync(faultId, photos);
        if (saved.Rejected.Count > 0)
        {
            return string.Join(" ", saved.Rejected);
        }
        if (saved.SavedUrls.Count == 0)
        {
            return "Dosyalar diske yazılamadı. Lütfen tekrar deneyin.";
        }

        var added = await _fieldWorkOrderApi.AddPhotosAsync(token, id, saved.SavedUrls, HttpContext.RequestAborted);
        if (added.Success)
        {
            return null;
        }

        await _photos.DeleteFilesAsync(faultId, saved.SavedUrls);
        return added.NotFound
            ? "Bu görev ekibinize ait değil."
            : added.Message;
    }
}
