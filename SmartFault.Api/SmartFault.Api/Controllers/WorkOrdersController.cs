using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Extensions;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// İş emirleri — Operations'ın okuma ve yazma uçları. Field'ın kendi görünümü
// ayrı bir rotada (FieldWorkOrdersController), farklı yetki/veri şekli.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/workorders")]
public class WorkOrdersController : ControllerBase
{
    private const int PageSize = 10;

    private readonly SmartFaultDbContext _context;
    private readonly INotificationService _notifications;
    private readonly IAuditService _audit;
    private readonly IEmployeeWorkloadService _workload;
    private readonly IWorkOrderAssignmentService _assignments;

    public WorkOrdersController(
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
    private string ClientIp => Request.Headers.TryGetValue("X-Client-Ip", out var header) && header.Count > 0
        ? header[0] ?? ""
        : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";

    private static WorkOrderListItem ToListItem(WorkOrder w) => new()
    {
        Id = w.Id,
        Team = w.Team,
        Location = w.Location,
        Priority = w.Priority.ToString(),
        Status = w.Status.ToString()
    };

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

    // Dashboard'ın aktif iş emirleri tablosu: reddedilen hariç, beklemedeki dahil.
    [HttpGet("active")]
    public async Task<IActionResult> GetActive(int take = 5)
    {
        var items = await _context.WorkOrders
            .Where(w => w.Status != WorkOrderStatus.Completed
                     && w.Status != WorkOrderStatus.Cancelled
                     && w.Status != WorkOrderStatus.Rejected)
            .OrderBy(w => w.DueOn)
            .Take(take)
            .Select(w => new ActiveWorkOrderItem
            {
                Id = w.Id,
                FaultId = w.FaultId,
                Team = w.Team,
                Priority = w.Priority.ToString(),
                Status = w.Status.ToString(),
                DueOn = w.DueOn
            })
            .ToListAsync();

        return Ok(items);
    }

    // Liste sorgusunda Include(Employee) yok; Employee bilgisi zaten SelectedOrder'da.
    [HttpGet]
    public async Task<IActionResult> GetAll(string? id, int page = 1)
    {
        var total = await _context.WorkOrders.CountAsync();
        if (total == 0)
        {
            return Ok(new WorkOrdersIndexResponse());
        }

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var workOrders = await _context.WorkOrders
            .OrderByDescending(w => w.CreatedOn)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var defaultId = await _context.WorkOrders
            .Where(w => w.Status != WorkOrderStatus.Cancelled)
            .OrderByDescending(w => w.CreatedOn)
            .Select(w => w.Id)
            .FirstOrDefaultAsync()
            ?? await _context.WorkOrders
                .OrderByDescending(w => w.CreatedOn)
                .Select(w => w.Id)
                .FirstOrDefaultAsync();

        var selectedId = id ?? defaultId;

        var selectedOrder = await _context.WorkOrders
            .Include(w => w.Employee)
            .Include(w => w.Assignments).ThenInclude(a => a.Employee)
            .FirstOrDefaultAsync(w => w.Id == selectedId);

        var selectedNotes = selectedId == null
            ? new List<WorkOrderNote>()
            : await _context.WorkOrderNotes
                .Where(n => n.WorkOrderId == selectedId)
                .OrderBy(n => n.CreatedOn)
                .ToListAsync();

        var employees = await _context.Employees
            .Include(e => e.Team)
            .OrderBy(e => e.Team!.Name).ThenBy(e => e.Name)
            .ToListAsync();

        return Ok(new WorkOrdersIndexResponse
        {
            Items = workOrders.Select(ToListItem).ToList(),
            TotalCount = total,
            Page = page,
            TotalPages = totalPages,
            SelectedOrder = selectedOrder == null ? null : ToDetail(selectedOrder),
            SelectedNotes = selectedNotes.Select(n => new WorkOrderNoteSummary
            {
                Id = n.Id,
                AuthorName = n.AuthorName,
                Team = n.Team,
                Body = n.Body,
                CreatedOn = n.CreatedOn
            }).ToList(),
            Employees = employees.Select(e => new EmployeeSummary
            {
                Id = e.Id,
                Name = e.Name,
                TeamName = e.Team?.Name ?? ""
            }).ToList()
        });
    }

    // Zaten iptal/reddedilmemiş bir iş emri olan arızalar hariç tutulur.
    private async Task<List<Fault>> EligibleFaultsAsync()
    {
        var faultIdsWithActiveOrder = await _context.WorkOrders
            .Where(w => w.Status != WorkOrderStatus.Cancelled && w.Status != WorkOrderStatus.Rejected)
            .Select(w => w.FaultId)
            .Distinct()
            .ToListAsync();

        return await _context.Faults
            .Include(f => f.Category)
            .Where(f => f.Status != FaultStatus.Resolved && !faultIdsWithActiveOrder.Contains(f.Id))
            .OrderByDescending(f => f.ReportedOn)
            .ToListAsync();
    }

    // Uygun arızalar + tüm personel (sıralı değil).
    [HttpGet("new")]
    public async Task<IActionResult> GetNewOrderData()
    {
        var faults = await EligibleFaultsAsync();
        var employees = await _context.Employees.Include(e => e.Team).ToListAsync();

        return Ok(new NewWorkOrderFormData
        {
            Faults = faults.Select(f => new EligibleFaultSummary
            {
                Id = f.Id,
                CategoryName = f.Category?.Name,
                Address = f.Address
            }).ToList(),
            Employees = employees.Select(e => new EmployeeSummary
            {
                Id = e.Id,
                Name = e.Name,
                TeamName = e.Team?.Name ?? ""
            }).ToList()
        });
    }

    // Doğrulama -> kayıt -> Primary atama -> iş yükü -> bildirim -> denetim kaydı.
    [HttpPost]
    public async Task<IActionResult> Create(CreateWorkOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FaultId))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Lütfen bir arıza seçin." });
        }

        if (request.EmployeeId is null or 0)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Lütfen bir personel seçin." });
        }

        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == request.FaultId);
        if (fault is null)
        {
            return NotFound();
        }

        var hasActiveOrder = await _context.WorkOrders
            .AnyAsync(w => w.FaultId == fault.Id
                        && w.Status != WorkOrderStatus.Cancelled
                        && w.Status != WorkOrderStatus.Rejected);
        if (hasActiveOrder)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Bu arızanın zaten aktif veya tamamlanmış bir iş emri var."
            });
        }

        var employee = await _context.Employees
            .Include(e => e.Team)
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId);
        if (employee is null)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Seçilen personel bulunamadı." });
        }

        var workOrder = new WorkOrder
        {
            Id = "WO-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            FaultId = fault.Id,
            CreatedOn = DateTime.Now,
            DueOn = request.DueOn,
            Notes = request.Notes ?? "",
            Status = WorkOrderStatus.Assigned,
            Priority = fault.Priority,
            Location = fault.Address,
            EmployeeId = employee.Id,
            Team = employee.Team?.Name ?? ""
        };

        fault.Status = FaultStatus.Assigned;
        fault.AssignedTeam = employee.Team?.Name ?? "";

        _context.WorkOrders.Add(workOrder);

        // Atama yazımı yalnızca WorkOrderAssignmentService üzerinden yapılır.
        await _assignments.SetInitialPrimaryAsync(workOrder, employee, saveChanges: false);

        // Önce kaydet: RecalculateAsync veritabanına sorgu atar, kaydedilmemiş satırı görmez.
        await _context.SaveChangesAsync();

        await _workload.RecalculateAsync(employee.Id);
        await _context.SaveChangesAsync();

        // Bildirim: atanan Field kullanıcısına ve arızayı bildiren Customer'a.
        var linkedFieldUser = await _context.Users.FirstOrDefaultAsync(u => u.EmployeeId == employee.Id);
        if (linkedFieldUser != null)
        {
            await _notifications.NotifyUserAsync(linkedFieldUser.Id, "workorder", "Yeni iş emri atandı",
                $"{workOrder.Id} · {fault.Address}", $"/Field/Tasks/Details/{workOrder.Id}");
        }

        if (fault.UserId is int customerUserId)
        {
            await _notifications.NotifyUserAsync(customerUserId, "assign", "Bir ekip yönlendirildi",
                $"{employee.Team?.Name ?? "Bir ekip"} artık {fault.Id} arızanızla ilgileniyor.", $"/Customer/Faults/Details/{fault.Id}");
        }

        await _audit.LogAsync(CurrentUserId,
            $"Work order created: {workOrder.Id} (fault {fault.Id}, assigned to {employee.Name})", "WorkOrders", ClientIp);

        return Ok(new WorkOrderWriteResponse { Id = workOrder.Id, EmployeeName = employee.Name });
    }

    // Burada Add yok, `wo` zaten tracked; RecalculateAsync güncel durumu görür.
    [HttpPost("{id}/advance")]
    public async Task<IActionResult> AdvanceStatus(string id)
    {
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo is null)
        {
            return NotFound();
        }

        if (!wo.Status.CanAdvance())
        {
            var detail = wo.Status switch
            {
                WorkOrderStatus.OnHold => $"{wo.Id} iş emri beklemede — önce saha ekibinin devam ettirmesi gerekir.",
                WorkOrderStatus.Rejected => $"{wo.Id} iş emri saha ekibi tarafından reddedildi ve ilerletilemez.",
                WorkOrderStatus.Cancelled => $"{wo.Id} iş emri iptal edildi.",
                _ => $"{wo.Id} iş emri zaten tamamlandı."
            };
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = detail });
        }

        wo.Status = (WorkOrderStatus)((int)wo.Status + 1);

        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == wo.FaultId);
        if (fault != null)
        {
            fault.Status = wo.Status.ToFaultStatus();
        }

        // Tamamlanan iş emrinde açık kalan tüm ekip görevleri kapanır.
        if (wo.Status == WorkOrderStatus.Completed)
        {
            await _assignments.EndAllActiveAsync(wo.Id, AssignmentEndReason.WorkOrderCompleted,
                "Work order completed.", saveChanges: false);
        }

        await _workload.RecalculateAsync(wo.EmployeeId);
        await _context.SaveChangesAsync();

        if (fault?.UserId is int customerUserId)
        {
            await _notifications.NotifyUserAsync(customerUserId, "fault", "Arıza durumu güncellendi",
                $"{fault.Id} numaralı arızanız artık: {fault.Status.Label()}.", $"/Customer/Faults/Details/{fault.Id}");
        }

        await _audit.LogAsync(CurrentUserId, $"Work order {wo.Id} advanced to {wo.Status}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse
        {
            Id = wo.Id,
            Message = $"{wo.Id} iş emri şu duruma ilerletildi: {wo.Status.Label()}."
        });
    }

    // Burada da Add yok, RecalculateAsync sırası güvenli.
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> CancelOrder(string id)
    {
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo is null)
        {
            return NotFound();
        }

        wo.Status = WorkOrderStatus.Cancelled;

        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == wo.FaultId);
        if (fault != null)
        {
            fault.Status = FaultStatus.Reported;
            fault.AssignedTeam = "Unassigned";
        }

        // İptal edilen iş emrinde hiçbir ekipte açık görev kalmaz; geçmiş korunur.
        await _assignments.EndAllActiveAsync(wo.Id, AssignmentEndReason.WorkOrderCancelled,
            "Work order cancelled.", saveChanges: false);

        await _workload.RecalculateAsync(wo.EmployeeId);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Work order cancelled: {wo.Id}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = $"{wo.Id} iş emri iptal edildi." });
    }

    // "Zaten senkronize" dalı da 200/başarı olarak döner, hata değil.
    [HttpPost("{id}/sync-fault")]
    public async Task<IActionResult> SyncFaultStatus(string id)
    {
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo is null)
        {
            return NotFound();
        }

        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == wo.FaultId);
        if (fault is null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{wo.Id} iş emrinin senkronize edilecek eşleşen bir arızası yok."
            });
        }

        // İptal edilen iş emrinin durumu arızaya kopyalanmaz.
        if (wo.Status == WorkOrderStatus.Cancelled)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{wo.Id} iş emri iptal edildi — {fault.Id} arızasına kopyalanacak bir durum yok."
            });
        }

        // Beklemedeki iş emrinin arızaya kopyalanacak bir aşaması yoktur.
        if (wo.Status == WorkOrderStatus.OnHold)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{wo.Id} iş emri beklemede — iş devam edene kadar arıza mevcut aşamasını korur."
            });
        }

        var target = wo.Status.ToFaultStatus();

        if (fault.Status == target)
        {
            return Ok(new WorkOrderActionResponse
            {
                Id = wo.Id,
                Message = $"{fault.Id} arızası {wo.Id} iş emriyle zaten senkronize ({target.Label()})."
            });
        }

        // Çözülmüş bir arızayı geri açmamak için.
        if (fault.Status == FaultStatus.Resolved && wo.Status != WorkOrderStatus.Completed)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{fault.Id} arızası zaten giderildi — senkronizasyon onu {target.Label()} olarak yeniden açar. " +
                         $"Bunun yerine {wo.Id} iş emrini Tamamlandı durumuna ilerletin."
            });
        }

        var previous = fault.Status;
        fault.Status = target;
        fault.AssignedTeam = wo.Team;

        await _workload.RecalculateAsync(wo.EmployeeId);
        await _context.SaveChangesAsync();

        if (fault.UserId is int customerUserId)
        {
            await _notifications.NotifyUserAsync(customerUserId, "fault", "Arıza durumu güncellendi",
                $"{fault.Id} numaralı arızanız artık: {fault.Status.Label()}.", $"/Customer/Faults/Details/{fault.Id}");
        }

        await _audit.LogAsync(CurrentUserId,
            $"Fault {fault.Id} status synced from work order {wo.Id}: {previous} -> {target}",
            "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse
        {
            Id = wo.Id,
            Message = $"{fault.Id} arızası {wo.Id} iş emrinden {target.Label()} durumuna senkronize edildi."
        });
    }

    // Devir: asıl mantık TransferPrimaryAsync'te, burada bildirim + denetim kaydı var.
    [HttpPost("{id}/transfer")]
    public async Task<IActionResult> TransferTeam(string id, TransferTeamRequest request)
    {
        var result = await _assignments.TransferPrimaryAsync(id, request.EmployeeId, request.Note);

        if (!result.Success)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = result.Message });
        }

        await NotifyTeamOfWorkOrderAsync(id, "İş emri ekibinize devredildi");

        await _audit.LogAsync(CurrentUserId, $"Work order {id} transferred: {result.Message}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = id, Message = result.Message });
    }

    [HttpPost("{id}/support")]
    public async Task<IActionResult> AddSupportingTeam(string id, AddSupportingTeamRequest request)
    {
        var result = await _assignments.AddSupportingAsync(id, request.EmployeeId);

        if (!result.Success)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = result.Message });
        }

        var employee = await _context.Employees.Include(e => e.Team).FirstOrDefaultAsync(e => e.Id == request.EmployeeId);
        if (employee?.Team?.Name is string supportTeam)
        {
            foreach (var userId in await FieldUserIdsForTeamAsync(supportTeam))
            {
                await _notifications.NotifyUserAsync(userId, "workorder", "Destek ekip olarak eklendiniz",
                    $"Ekibiniz {id} iş emrine destek veriyor.", $"/Field/Tasks/Details/{id}");
            }
        }

        await _audit.LogAsync(CurrentUserId, $"Supporting team added to work order {id}: {result.Message}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = id, Message = result.Message });
    }

    // Başarısızlık 404 değil, 400 olarak döner.
    [HttpPost("{id}/support/{assignmentId}/remove")]
    public async Task<IActionResult> RemoveSupportingTeam(string id, int assignmentId)
    {
        var result = await _assignments.RemoveSupportingAsync(assignmentId);

        if (!result.Success)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = result.Message });
        }

        await _audit.LogAsync(CurrentUserId, $"Supporting team removed from work order {id}", "WorkOrders", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = id, Message = result.Message });
    }

    // Boş not sessizce yok sayılır; Operations notlarında Team hep "Dispatch".
    [HttpPost("{id}/notes")]
    public async Task<IActionResult> AddNote(string id, AddWorkOrderNoteRequest request)
    {
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo is null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(request.Note))
        {
            _context.WorkOrderNotes.Add(new WorkOrderNote
            {
                WorkOrderId = wo.Id,
                AuthorUserId = CurrentUserId,
                AuthorName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Operations",
                Team = "Dispatch",
                Body = request.Note.Trim(),
                CreatedOn = DateTime.Now
            });
            await _context.SaveChangesAsync();
            await _audit.LogAsync(CurrentUserId, $"Note added to work order {wo.Id}", "WorkOrders", ClientIp);
        }

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = "" });
    }

    // Audit kaydı bilerek yok.
    [HttpPost("{id}/materials")]
    public async Task<IActionResult> LogMaterials(string id, LogMaterialsRequest request)
    {
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == id);
        if (wo is null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(request.Materials))
        {
            var items = request.Materials
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            wo.Materials.AddRange(items);
            await _context.SaveChangesAsync();
        }

        return Ok(new WorkOrderActionResponse { Id = wo.Id, Message = "" });
    }

    // Bir iş emrinin şu anki sahibi ekibine bağlı aktif Field kullanıcıları.
    private async Task NotifyTeamOfWorkOrderAsync(string workOrderId, string title)
    {
        var wo = await _context.WorkOrders.FirstOrDefaultAsync(w => w.Id == workOrderId);
        if (wo == null)
        {
            return;
        }

        foreach (var userId in await FieldUserIdsForTeamAsync(wo.Team))
        {
            await _notifications.NotifyUserAsync(userId, "workorder", title,
                $"{wo.Id} · {wo.Location}", $"/Field/Tasks/Details/{wo.Id}");
        }
    }

    private async Task<List<int>> FieldUserIdsForTeamAsync(string teamName)
        => await _context.Users
            .Where(u => u.EmployeeId != null && u.Active)
            .Join(_context.Employees.Where(e => e.Team!.Name == teamName),
                  u => u.EmployeeId, e => e.Id, (u, e) => u.Id)
            .ToListAsync();
}
