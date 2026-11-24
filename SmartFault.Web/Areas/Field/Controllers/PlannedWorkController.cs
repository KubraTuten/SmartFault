using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFault.Web.Models.ViewModels.Field;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

namespace SmartFault.Web.Areas.Field.Controllers;

// Saha personelinin kendi ekibine atanmış planlı kesintileri görmesi ve tamamlaması.
// Oluşturma/düzenleme/iptal yok; tüm sorgular ekip adıyla sınırlı ve API üzerinden.
[Area("Field")]
[Authorize(Roles = "Field")]
public class PlannedWorkController : Controller
{
    private readonly IOutageApi _outageApi;
    private readonly IOutageService _outages;

    public PlannedWorkController(IOutageApi outageApi, IOutageService outages)
    {
        _outageApi = outageApi;
        _outages = outages;
    }

    public async Task<IActionResult> Index()
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return View(new List<PlannedWorkVm>());
        }

        var result = await _outageApi.GetForFieldAsync(token, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["OutageError"] = "Planlı işler şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            ViewData["TeamName"] = "";
            return View(new List<PlannedWorkVm>());
        }

        ViewData["TeamName"] = result.TeamName;

        var now = DateTime.Now;
        var rows = result.Assignments
            .Select(a => new PlannedWorkVm
            {
                Assignment = a,
                Bucket = _outages.Classify(a.Status, a.StartsOn, a.EndsOn, now)
            })
            .OrderBy(r => r.IsDone)
            .ThenBy(r => r.Assignment.StartsOn)
            .ToList();

        return View(rows);
    }

    public async Task<IActionResult> Details(string id)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _outageApi.GetForFieldAsync(token, HttpContext.RequestAborted);
        if (result is null)
        {
            TempData["OutageError"] = "Planlı iş şu anda alınamıyor. Lütfen daha sonra tekrar deneyin.";
            return RedirectToAction(nameof(Index));
        }

        // Liste API tarafında zaten kendi ekibimle sınırlandı; başka ekibin kesintisi NotFound döner.
        var assignment = result.Assignments.FirstOrDefault(a => a.OutageId == id);
        if (assignment is null)
        {
            return NotFound();
        }

        return View(new PlannedWorkVm
        {
            Assignment = assignment,
            Bucket = _outages.Classify(assignment.Status, assignment.StartsOn, assignment.EndsOn, DateTime.Now)
        });
    }

    // Görevi tamamlandı işaretler; kesintinin kendi durumunu değiştirmez, onu Operations kapatır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkDone(string id, int assignmentId, string? note)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token))
        {
            TempData["OutageError"] = "Oturum bilgisi eksik; lütfen yeniden giriş yapın.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _outageApi.CompleteAssignmentAsync(token, assignmentId, note, HttpContext.RequestAborted);

        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Success)
        {
            TempData["OutageError"] = result.ErrorMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["PlannedWorkSuccess"] = "Ekibinizin planlı işi tamamlandı olarak işaretlendi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
