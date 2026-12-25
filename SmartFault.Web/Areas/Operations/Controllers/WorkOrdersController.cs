using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using SmartFault.Web.Models;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Operations.Controllers;

[Area("Operations")]
[Authorize(Roles = "Operations")]
public class WorkOrdersController : Controller
{
    private readonly IWorkOrderApi _workOrderApi;

    public WorkOrdersController(IWorkOrderApi workOrderApi)
    {
        _workOrderApi = workOrderApi;
    }

    // Liste + seçili detay + notlar + personel listesi tek API çağrısında.
    public async Task<IActionResult> Index(string? id, int page = 1)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<WorkOrderListItemApiModel>());
        }

        var result = await _workOrderApi.GetAllAsync(token, id, page, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["WorkOrderError"] = "İş emirleri şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return View(new List<WorkOrderListItemApiModel>());
        }

        ViewData["Selected"] = result.SelectedOrder?.Id;
        ViewData["SelectedOrder"] = result.SelectedOrder;
        ViewData["SelectedNotes"] = result.SelectedNotes;
        ViewBag.Employees = result.Employees;
        ViewData["TotalCount"] = result.TotalCount;
        ViewData["Page"] = result.Page;
        ViewData["TotalPages"] = result.TotalPages;

        return View(result.Items);
    }

    // Uygun arızalar ve personel listesi API üzerinden.
    [HttpGet]
    public async Task<IActionResult> Create(string? faultId = null)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var formData = await _workOrderApi.GetNewOrderDataAsync(token, HttpContext.RequestAborted);
        if (formData is null)
        {
            TempData["WorkOrderError"] = "Yeni iş emri formu şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Faults = formData.Faults;
        ViewBag.Employees = formData.Employees;
        // "Create work order" ikonuyla Fault Register'dan gelindiyse ilgili fault önceden seçili gelsin.
        return View(new WorkOrder { FaultId = faultId ?? "", DueOn = DateTime.Today.AddDays(1).AddHours(17) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkOrder workOrder)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        // Doğrulama, kayıt, bildirim ve denetim kaydı API'de; ModelState hataları API'nin 400 mesajından.
        var result = await _workOrderApi.CreateAsync(token, new CreateWorkOrderRequest
        {
            FaultId = workOrder.FaultId,
            EmployeeId = workOrder.EmployeeId,
            DueOn = workOrder.DueOn,
            Notes = workOrder.Notes
        }, HttpContext.RequestAborted);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "İş emri oluşturulamadı.");

            var formData = await _workOrderApi.GetNewOrderDataAsync(token, HttpContext.RequestAborted);
            ViewBag.Faults = formData?.Faults ?? new List<EligibleFaultApiModel>();
            ViewBag.Employees = formData?.Employees ?? new List<EmployeeApiModel>();
            return View(workOrder);
        }

        TempData["WorkOrderSuccess"] = string.IsNullOrEmpty(result.EmployeeName)
            ? $"{result.Id} iş emri oluşturuldu."
            : $"{result.Id} iş emri oluşturuldu ve {result.EmployeeName} kişisine atandı.";
        return RedirectToAction(nameof(Index));
    }

    // Doğrulama/kayıt/bildirim/denetim API'de; mesaj olduğu gibi TempData'ya gider.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceStatus(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.AdvanceStatusAsync(token, id, HttpContext.RequestAborted);
        if (result.NotFound)
        {
            return NotFound();
        }

        TempData[result.Success ? "WorkOrderSuccess" : "WorkOrderError"] = result.Message;
        return RedirectToAction(nameof(Index), new { id });
    }

    // Devir: işin sahibi başka ekibe geçer, destek ekipleri etkilenmez. Mantık API'de.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TransferTeam(string id, int employeeId, string? note)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.TransferTeamAsync(token, id,
            new TransferTeamRequest { EmployeeId = employeeId, Note = note }, HttpContext.RequestAborted);

        TempData[result.Success ? "WorkOrderSuccess" : "WorkOrderError"] = result.Message;
        return RedirectToAction(nameof(Index), new { id });
    }

    /* DESTEK EKLEME — yardımcı ekip eklenir; iş sahibi ve durum değişmez. */
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSupportingTeam(string id, int employeeId)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.AddSupportingTeamAsync(token, id,
            new AddSupportingTeamRequest { EmployeeId = employeeId }, HttpContext.RequestAborted);

        TempData[result.Success ? "WorkOrderSuccess" : "WorkOrderError"] = result.Message;
        return RedirectToAction(nameof(Index), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveSupportingTeam(int assignmentId, string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.RemoveSupportingTeamAsync(token, id, assignmentId, HttpContext.RequestAborted);

        TempData[result.Success ? "WorkOrderSuccess" : "WorkOrderError"] = result.Message;
        return RedirectToAction(nameof(Index), new { id });
    }

    // Kayıt + denetim kaydı API'de. Bu iki action hiçbir TempData mesajı göstermez.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(string id, string note)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.AddNoteAsync(token, id, note, HttpContext.RequestAborted);
        if (result.NotFound)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LogMaterials(string id, string materials)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.LogMaterialsAsync(token, id, materials, HttpContext.RequestAborted);
        if (result.NotFound)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.CancelOrderAsync(token, id, HttpContext.RequestAborted);
        if (result.NotFound)
        {
            return NotFound();
        }

        TempData[result.Success ? "WorkOrderSuccess" : "WorkOrderError"] = result.Message;
        return RedirectToAction(nameof(Index), new { id });
    }

    // İş emrinin durumunu bağlı arızayla senkronize eder; kurallar ve mesaj metni API'de.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncFaultStatus(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["WorkOrderError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index), new { id });
        }

        var result = await _workOrderApi.SyncFaultStatusAsync(token, id, HttpContext.RequestAborted);
        if (result.NotFound)
        {
            return NotFound();
        }

        TempData[result.Success ? "WorkOrderSuccess" : "WorkOrderError"] = result.Message;
        return RedirectToAction(nameof(Index), new { id });
    }
}
