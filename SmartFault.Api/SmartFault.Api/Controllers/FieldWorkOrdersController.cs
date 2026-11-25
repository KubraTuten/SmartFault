using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Helpers;
using SmartFault.Api.Extensions;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Field'ın iş emri görünümü: yalnızca ekibinin sahip olduğu veya destek çağrıldığı işler.
[Authorize(Roles = "Field")]
[ApiController]
[Route("api/workorders/field")]
public class FieldWorkOrdersController : ControllerBase
{
    private const int PageSize = 10;

    private readonly SmartFaultDbContext _context;
    private readonly INotificationService _notifications;
    private readonly IAuditService _audit;
    private readonly IEmployeeWorkloadService _workload;
    private readonly IWorkOrderAssignmentService _assignments;

    public FieldWorkOrdersController(
        SmartFaultDbContext context, INotificationService notifications, IAuditService audit,
        IEmployeeWorkloadService workload, IWorkOrderAssignmentService assignments)
    {
        _context = context;
        _notifications = notifications;
        _audit = audit;
        _workload = workload;
        _assignments = assignments;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    // Gerçek son kullanıcı IP'si; Web X-Client-Ip başlığıyla iletir.
    private string ClientIp => ClientIpResolver.Resolve(HttpContext);

    // JWT'deki EmployeeId claim'i üzerinden oturumdaki personel kaydı.
    private async Task<Employee?> CurrentEmployeeAsync()
    {
        if (!int.TryParse(User.FindFirst("EmployeeId")?.Value, out var employeeId))
        {
            return null;
        }

        return await _context.Employees
            .Include(e => e.Team)
            .FirstOrDefaultAsync(e => e.Id == employeeId);
    }

    // Kabul/red/tamamlama gibi bağlayıcı eylemler yalnızca sahip ekibe açık.
    private async Task<WorkOrder?> WorkOrderAsPrimaryAsync(string id, Employee employee)
    {
        var teamName = employee.Team?.Name ?? "";
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo == null)
        {
            return null;
        }

        var role = await _assignments.ActiveRoleForTeamAsync(id, teamName);
        if (role == AssignmentRole.Supporting)
        {
            return null;
        }

        return role == AssignmentRole.Primary || wo.Team == teamName ? wo : null;
    }

    // Not/malzeme gibi eylemlere destek ekip de erişebilir.
    private async Task<WorkOrder?> WorkOrderForCurrentTeamAsync(string id, Employee employee)
    {
        var teamName = employee.Team?.Name ?? "";
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo == null)
        {
            return null;
        }

        if (wo.Team == teamName)
        {
            return wo;
        }

        return await _assignments.ActiveRoleForTeamAsync(id, teamName) is not null ? wo : null;
    }

    // İş emrinin durumunu bağlı arızaya yansıtır.
    private async Task<Fault?> SyncFaultAsync(WorkOrder wo)
    {
        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == wo.FaultId);
        if (fault != null)
        {
            fault.Status = wo.Status.ToFaultStatus();
            fault.AssignedTeam = wo.Team;
        }

        return fault;
    }

    private static void ClearHold(WorkOrder wo)
    {
        wo.HoldReason = null;
        wo.HoldNote = null;
        wo.OnHoldSince = null;
        wo.PreHoldStatus = null;
    }

    private static FieldWorkOrderListItem ToListItem(WorkOrder w) => new()
    {
        Id = w.Id,
        FaultId = w.FaultId,
        Location = w.Location,
        DueOn = w.DueOn,
        Priority = w.Priority.ToString(),
        Status = w.Status.ToString()
    };

    // WorkOrdersController.ToDetail ile aynı şekil, ayrı bir kopya.
    private static WorkOrderDetail ToDetail(WorkOrder w) => new()
    {
        Id = w.Id,
        FaultId = w.FaultId,
        Priority = w.Priority.ToString(),
        EmployeeId = w.EmployeeId,
        EmployeeName = w.Employee?.Name,
        Team = w.Team,
        Location = w.Location,
        CreatedOn = w.CreatedOn,
        DueOn = w.DueOn,
        Status = w.Status.ToString(),
        Notes = w.Notes,
        Materials = w.Materials,
        AcceptedOn = w.AcceptedOn,
        HoldReason = w.HoldReason?.ToString(),
        HoldNote = w.HoldNote,
        OnHoldSince = w.OnHoldSince,
        PreHoldStatus = w.PreHoldStatus?.ToString(),
        RejectionReason = w.RejectionReason?.ToString(),
        RejectionNote = w.RejectionNote,
        RejectedOn = w.RejectedOn,
        Assignments = w.Assignments.Select(a => new WorkOrderAssignmentSummary
        {
            Id = a.Id,
            Team = a.Team,
            EmployeeId = a.EmployeeId,
            EmployeeName = a.Employee?.Name,
            Role = a.Role.ToString(),
            AssignedOn = a.AssignedOn,
            EndedOn = a.EndedOn,
            EndReason = a.EndReason?.ToString(),
            EndNote = a.EndNote
        }).ToList()
    };

    // FaultsController.ToSummary ile aynı şekil, ayrı bir kopya.
    private static FaultSummary ToFaultSummary(Fault f) => new()
    {
        Id = f.Id,
        ReportedOn = f.ReportedOn,
        CategoryId = f.CategoryId,
        CategoryName = f.Category?.Name,
        Description = f.Description,
        Address = f.Address,
        Latitude = f.Latitude,
        Longitude = f.Longitude,
        Priority = f.Priority.ToString(),
        Status = f.Status.ToString(),
        AssignedTeam = f.AssignedTeam,
        ReporterName = f.ReporterName,
        ReporterPhone = f.ReporterPhone,
        Rating = f.Rating,
        RatingComment = f.RatingComment,
        Photos = f.Photos.OrderBy(p => p.Id).Select(p => new FaultPhotoSummary
        {
            Id = p.Id,
            Url = p.Url,
            UploadedOn = p.UploadedOn,
            Source = p.Source.ToString()
        }).ToList(),
        Ai = f.Ai == null ? null : new AiAnalysisSummary
        {
            PredictedCategory = f.Ai.PredictedCategory,
            Confidence = f.Ai.Confidence,
            SuggestedPriority = f.Ai.SuggestedPriority.ToString(),
            Accepted = f.Ai.Accepted,
            Alternatives = f.Ai.Alternatives.Select(a => new AiAlternativeSummary
            {
                Label = a.Label,
                Percent = a.Percent
            }).ToList()
        }
    };

    // Sahip olunan + destek çağrılan işler; Employee kaydı yoksa 401.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var teamName = employee.Team?.Name ?? "";

        var supportedIds = await _context.WorkOrderAssignments
            .Where(a => a.Team == teamName && a.EndedOn == null)
            .Select(a => a.WorkOrderId)
            .ToListAsync();

        var tasks = await _context.WorkOrders
            .Where(w => w.Team == teamName || supportedIds.Contains(w.Id))
            .ToListAsync();

        return Ok(new FieldWorkOrdersIndexResponse
        {
            TeamName = teamName,
            Items = tasks.Select(ToListItem).ToList()
        });
    }

    [HttpGet("completed")]
    public async Task<IActionResult> Completed(int page = 1)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var teamName = employee.Team?.Name ?? "";

        var total = await _context.WorkOrders
            .CountAsync(w => w.Team == teamName && w.Status == WorkOrderStatus.Completed);

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var tasks = await _context.WorkOrders
            .Where(w => w.Team == teamName && w.Status == WorkOrderStatus.Completed)
            .OrderByDescending(w => w.DueOn)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return Ok(new PagedFieldWorkOrders
        {
            Items = tasks.Select(ToListItem).ToList(),
            Page = page,
            TotalPages = totalPages
        });
    }

    // WorkOrder + Fault + notlar + rol tek gövdede.
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(string id)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var teamName = employee.Team?.Name ?? "";

        var wo = await _context.WorkOrders
            .Include(w => w.Employee)
            .Include(w => w.Assignments).ThenInclude(a => a.Employee)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (wo == null)
        {
            return NotFound();
        }

        // Yalnızca sahip veya destek ekip görüntüleyebilir.
        var role = await _assignments.ActiveRoleForTeamAsync(id, teamName);
        if (role is null && wo.Team != teamName)
        {
            return NotFound();
        }

        var fault = await _context.Faults
            .Include(f => f.Category)
            .Include(f => f.Photos)
            .FirstOrDefaultAsync(f => f.Id == wo.FaultId);
        if (fault == null)
        {
            return NotFound();
        }

        var notes = await _context.WorkOrderNotes
            .Where(n => n.WorkOrderId == id)
            .OrderBy(n => n.CreatedOn)
            .ToListAsync();

        return Ok(new FieldTaskDetail
        {
            Order = ToDetail(wo),
            Fault = ToFaultSummary(fault),
            // Atama kaydı yoksa (eski kayıt) ekip adı eşleşmesi Primary sayılır.
            MyRole = (role ?? AssignmentRole.Primary).ToString(),
            Notes = notes.Select(n => new WorkOrderNoteSummary
            {
                Id = n.Id,
                AuthorName = n.AuthorName,
                Team = n.Team,
                Body = n.Body,
                CreatedOn = n.CreatedOn
            }).ToList()
        });
    }

    [HttpPost("{id}/accept")]
    public async Task<IActionResult> Accept(string id)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderAsPrimaryAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (wo.Status != WorkOrderStatus.Assigned)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu görev kabul edilmeyi beklemiyor." });
        }

        wo.Status = WorkOrderStatus.Accepted;
        wo.AcceptedOn = DateTime.Now;

        await SyncFaultAsync(wo);
        await _workload.RecalculateAsync(employee.Id);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId,
            $"{wo.Id} iş emri '{wo.Team}' ekibi tarafından kabul edildi (Saha)", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = $"{wo.Id} iş emri kabul edildi." });
    }

    // Reddetme yalnızca iş başlamadan (Assigned/Accepted) mümkün; sebep zorunlu.
    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(string id, RejectWorkOrderRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderAsPrimaryAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (wo.Status is not (WorkOrderStatus.Assigned or WorkOrderStatus.Accepted))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bir görev yalnızca iş başlamadan önce reddedilebilir." });
        }

        if (string.IsNullOrWhiteSpace(request.Note))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu görevi neden alamadığınızı açıklayın." });
        }

        wo.Status = WorkOrderStatus.Rejected;
        wo.RejectionReason = request.Reason;
        wo.RejectionNote = request.Note.Trim();
        wo.RejectedOn = DateTime.Now;
        wo.AcceptedOn = null;
        ClearHold(wo);

        // Arıza dispatch'e geri döner: takım boşalır, durum Reviewed olur.
        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == wo.FaultId);
        if (fault != null)
        {
            fault.Status = wo.Status.ToFaultStatus();
            fault.AssignedTeam = "Unassigned";
        }

        await _assignments.EndAllActiveAsync(wo.Id, AssignmentEndReason.Rejected, wo.RejectionNote, saveChanges: false);
        await _context.SaveChangesAsync();

        await _notifications.NotifyRoleAsync(Role.Operations, "workorder", "İş emri reddedildi",
            $"{wo.Id}, {wo.Team} tarafından reddedildi — {request.Reason.Label()}.", $"/Operations/WorkOrders?id={wo.Id}");

        await _audit.LogAsync(CurrentUserId,
            $"{wo.Id} iş emri '{wo.Team}' ekibi tarafından reddedildi: {request.Reason.Label()} — {wo.RejectionNote}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse
        {
            Id = wo.Id,
            Message = $"{wo.Id} işini reddettiniz. Sevkiyat bilgilendirildi."
        });
    }

    // Beklemeye alma iş emrini durdurur, arıza durumuna bilerek dokunmaz.
    [HttpPost("{id}/hold")]
    public async Task<IActionResult> Hold(string id, HoldWorkOrderRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderAsPrimaryAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (wo.Status is not (WorkOrderStatus.Accepted or WorkOrderStatus.TeamOnTheWay or WorkOrderStatus.InProgress))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Yalnızca kabul edilmiş, yolda veya devam eden bir görev beklemeye alınabilir." });
        }

        wo.PreHoldStatus = wo.Status;
        wo.Status = WorkOrderStatus.OnHold;
        wo.HoldReason = request.Reason;
        wo.HoldNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        wo.OnHoldSince = DateTime.Now;

        await _context.SaveChangesAsync();

        await _notifications.NotifyRoleAsync(Role.Operations, "workorder", "İş emri beklemede",
            $"{wo.Id}, {wo.Team} tarafından beklemeye alındı — {request.Reason.Label()}.", $"/Operations/WorkOrders?id={wo.Id}");

        await _audit.LogAsync(CurrentUserId,
            $"{wo.Id} iş emri '{wo.Team}' ekibi tarafından beklemeye alındı: {request.Reason.Label()}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = $"{wo.Id} iş emri beklemeye alındı." });
    }

    // PreHoldStatus'a geri döner.
    [HttpPost("{id}/resume")]
    public async Task<IActionResult> Resume(string id)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderAsPrimaryAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (wo.Status != WorkOrderStatus.OnHold)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu görev beklemede değil." });
        }

        // PreHoldStatus normalde doludur; savunma amaçlı Accepted'a düşülür.
        wo.Status = wo.PreHoldStatus ?? WorkOrderStatus.Accepted;
        ClearHold(wo);

        await SyncFaultAsync(wo);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId,
            $"{wo.Id} iş emri '{wo.Team}' ekibi tarafından devam ettirildi -> {wo.Status.Label()}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = $"{wo.Id} iş emri {wo.Status.Label()} durumuna devam ediyor." });
    }

    // Merdiven yalnızca kabul edilmiş işlerde ilerler; Operations'ınki ayrı bir uç.
    [HttpPost("{id}/advance")]
    public async Task<IActionResult> AdvanceStatus(string id)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderAsPrimaryAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (wo.Status is not (WorkOrderStatus.Accepted or WorkOrderStatus.TeamOnTheWay or WorkOrderStatus.InProgress))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bu görev mevcut durumundan ilerletilemez." });
        }

        wo.Status = (WorkOrderStatus)((int)wo.Status + 1);

        var fault = await SyncFaultAsync(wo);

        // İş tamamlandıysa bu iş emrindeki tüm ekip görevleri kapanır.
        if (wo.Status == WorkOrderStatus.Completed)
        {
            await _assignments.EndAllActiveAsync(wo.Id, AssignmentEndReason.WorkOrderCompleted,
                "İş emri tamamlandı.", saveChanges: false);
        }

        await _workload.RecalculateAsync(employee.Id);
        await _context.SaveChangesAsync();

        if (fault?.UserId is int customerUserId)
        {
            await _notifications.NotifyUserAsync(customerUserId, "fault", "Arıza durumu güncellendi",
                $"{fault.Id} numaralı arızanız artık: {fault.Status.Label()}.", $"/Customer/Faults/Details/{fault.Id}");
        }

        await _audit.LogAsync(CurrentUserId, $"{wo.Id} iş emri şu duruma ilerletildi: {wo.Status.Label()} (Saha)", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = $"{wo.Id} iş emri şu duruma ilerletildi: {wo.Status.Label()}." });
    }

    // Tek malzeme ekler (Operations'ın toplu LogMaterials'ından ayrı); boş girdi yok sayılır.
    [HttpPost("{id}/materials")]
    public async Task<IActionResult> AddMaterial(string id, AddMaterialRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderForCurrentTeamAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(request.Material))
        {
            wo.Materials.Add(request.Material.Trim());
            await _context.SaveChangesAsync();
        }

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = "" });
    }

    // Destek ekip de not ekleyebilir; istek şekli Operations'ınkiyle aynı.
    [HttpPost("{id}/notes")]
    public async Task<IActionResult> SaveNote(string id, AddWorkOrderNoteRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderForCurrentTeamAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            _context.WorkOrderNotes.Add(new WorkOrderNote
            {
                WorkOrderId = wo.Id,
                AuthorUserId = CurrentUserId,
                AuthorName = employee.Name,
                Team = employee.Team?.Name ?? "",
                Body = request.Note.Trim(),
                CreatedOn = DateTime.Now
            });
            await _context.SaveChangesAsync();
            await _audit.LogAsync(CurrentUserId, $"{wo.Id} iş emrine not eklendi (Saha)", "WorkOrders", ClientIp);
        }

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = "" });
    }

    // Sahadan fotoğraf: dosyalar Web'de kaydedilir, burada yalnızca adresler kayda geçer.
    // Adresler iş emrinin bağlı olduğu arızanın klasörünü göstermelidir.
    [HttpPost("{id}/photos")]
    public async Task<IActionResult> AddPhotos(string id, AddFieldPhotosRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        if (employee == null)
        {
            return Unauthorized();
        }

        var wo = await WorkOrderForCurrentTeamAsync(id, employee);
        if (wo == null)
        {
            return NotFound();
        }

        var urls = request.PhotoUrls ?? new List<string>();
        if (urls.Count == 0)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "En az bir fotoğraf gönderilmelidir." });
        }

        if (FaultInputValidator.ValidatePhotoUrls(wo.FaultId, urls) is string photoError)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = photoError });
        }

        if (urls.Distinct().Count() != urls.Count)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Aynı fotoğraf birden fazla kez gönderildi." });
        }

        var existing = await _context.FaultPhotos.CountAsync(p => p.FaultId == wo.FaultId);
        if (existing + urls.Count > FaultInputValidator.MaxPhotosPerFault)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"Bir arızaya en fazla {FaultInputValidator.MaxPhotosPerFault} fotoğraf eklenebilir; şu anda {existing} fotoğraf var."
            });
        }

        var now = DateTime.Now;
        foreach (var url in urls)
        {
            _context.FaultPhotos.Add(new FaultPhoto
            {
                FaultId = wo.FaultId,
                Url = url,
                UploadedOn = now,
                Source = PhotoSource.Field,
                UploadedByUserId = CurrentUserId
            });
        }

        await _context.SaveChangesAsync();
        await _audit.LogAsync(CurrentUserId,
            $"{wo.Id} iş emri üzerinden {wo.FaultId} arızasına {urls.Count} saha fotoğrafı eklendi", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = "" });
    }
}
