using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.Enums;
using SmartFault.Web.Models.ViewModels.Field;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Field.Controllers;

[Area("Field")]
[Authorize(Roles = "Field")]
public class TasksController : Controller
{
    private readonly IFieldWorkOrderApi _fieldWorkOrderApi;

    public TasksController(IFieldWorkOrderApi fieldWorkOrderApi)
    {
        _fieldWorkOrderApi = fieldWorkOrderApi;
    }

    // Liste API üzerinden; Employee kaydı bulunamazsa (401) Login'e yönlendirilir.
    public async Task<IActionResult> Index()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.GetAllAsync(token, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.GetDetailsAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.GetCompletedAsync(token, page, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.AddMaterialAsync(token, id, material, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.AcceptAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.RejectAsync(token, id, reason, note, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.HoldAsync(token, id, reason, note, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.ResumeAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.AdvanceStatusAsync(token, id, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
    public async Task<IActionResult> SaveNote(string id, string note)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            return RedirectToAction("Login", "Account");
        }

        var result = await _fieldWorkOrderApi.SaveNoteAsync(token, id, note, HttpContext.RequestAborted);
        if (result.NoEmployee)
        {
            return RedirectToAction("Login", "Account");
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
}
