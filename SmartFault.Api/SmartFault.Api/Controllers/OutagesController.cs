using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Helpers;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Planlı kesintiler — okuma, oluşturma/düzenleme/iptal/silme, ekip atama uçları.
[ApiController]
[Route("api/[controller]")]
public class OutagesController : ControllerBase
{
    private const int PageSize = 10;

    // Türkçe büyük/küçük harf ve aksan farkı gözetmeden arama yapılabilsin diye.
    private const string SearchCollation = "Latin1_General_CI_AI";

    private readonly SmartFaultDbContext _context;
    private readonly IAuditService _audit;
    private readonly INotificationService _notifications;

    public OutagesController(SmartFaultDbContext context, IAuditService audit, INotificationService notifications)
    {
        _context = context;
        _audit = audit;
        _notifications = notifications;
    }

    // Gerçek son kullanıcı IP'si; Web X-Client-Ip başlığıyla iletir.
    private string ClientIp => Request.Headers.TryGetValue("X-Client-Ip", out var header) && header.Count > 0
        ? header[0] ?? ""
        : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";

    // Ortak alan doğrulaması — Create ve Edit aynı kuralları kullanır.
    private static string? ValidateInput(string? area, DateTime startsOn, DateTime endsOn, string? publicDescription)
    {
        if (string.IsNullOrWhiteSpace(area) || string.IsNullOrWhiteSpace(publicDescription))
        {
            return "Bölge ve müşteriye gösterilen açıklama zorunludur.";
        }

        if (area.Length > InputLimits.Address || publicDescription.Length > InputLimits.Description)
        {
            return "Bir veya daha fazla alan çok uzun.";
        }

        if (endsOn < startsOn)
        {
            return "Kesinti başlamadan bitemez.";
        }

        return null;
    }

    // Açık atamaları kapatır; kaydetmeyi Edit'ten ayrı olarak kendisi yapar.
    private async Task EndAllActiveAssignmentsAsync(string outageId, string endNote, CancellationToken ct)
    {
        var open = await _context.OutageAssignments
            .Where(a => a.OutageId == outageId && a.EndedOn == null)
            .ToListAsync(ct);

        if (open.Count == 0)
        {
            return;
        }

        var now = DateTime.Now;
        foreach (var assignment in open)
        {
            assignment.EndedOn = now;
            assignment.EndNote = endNote;
        }

        await _context.SaveChangesAsync(ct);
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    // Oturum açan Field kullanıcısının Employee+Team kaydı.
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

    private async Task<List<int>> FieldUserIdsForTeamAsync(string teamName)
        => await _context.Users
            .Where(u => u.EmployeeId != null && u.Active)
            .Join(_context.Employees.Where(e => e.Team!.Name == teamName),
                  u => u.EmployeeId, e => e.Id, (u, e) => u.Id)
            .ToListAsync();

    // Tüm kesintiler; bucketleme ve 30 günlük geçmiş sınırı çağıran tarafta.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var outages = await _context.PlannedOutages
            .Select(o => new OutageSummary
            {
                Id = o.Id,
                Area = o.Area,
                StartsOn = o.StartsOn,
                EndsOn = o.EndsOn,
                PublicDescription = o.PublicDescription,
                Status = o.Status.ToString()
            })
            .ToListAsync();

        return Ok(outages);
    }

    // Operations listesi ayrı bir uç: InternalNote/iptal sebebi taşır ve yetki ister.
    [Authorize(Roles = "Operations")]
    [HttpGet("operations")]
    public async Task<IActionResult> GetForOperations(string? q, OutageStatus? status, int page = 1)
    {
        var query = _context.PlannedOutages.AsQueryable();

        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(o =>
                EF.Functions.Collate(o.Id, SearchCollation).Contains(term)
                || EF.Functions.Collate(o.Area, SearchCollation).Contains(term)
                || EF.Functions.Collate(o.PublicDescription, SearchCollation).Contains(term));
        }

        if (status is OutageStatus selected)
        {
            query = query.Where(o => o.Status == selected);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var outages = await query
            .OrderByDescending(o => o.StartsOn)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(o => new OutageDetail
            {
                Id = o.Id,
                Area = o.Area,
                StartsOn = o.StartsOn,
                EndsOn = o.EndsOn,
                PublicDescription = o.PublicDescription,
                InternalNote = o.InternalNote,
                Status = o.Status.ToString(),
                CancelledOn = o.CancelledOn,
                CancellationReason = o.CancellationReason,
                // Aktif/geçmiş ayrımı çağıran tarafta yapılır.
                Assignments = o.Assignments.Select(a => new OutageAssignmentSummary
                {
                    Id = a.Id,
                    Team = a.Team,
                    AssignedOn = a.AssignedOn,
                    EndedOn = a.EndedOn,
                    EndNote = a.EndNote
                }).ToList()
            })
            .ToListAsync();

        return Ok(new PagedOutages
        {
            Items = outages,
            TotalCount = total,
            Page = page,
            TotalPages = totalPages
        });
    }

    // Doğrulama -> Id üretimi -> kayıt -> müşteri duyurusu -> denetim kaydı.
    [Authorize(Roles = "Operations")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateOutageRequest request)
    {
        if (ValidateInput(request.Area, request.StartsOn, request.EndsOn, request.PublicDescription) is string error)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = error });
        }

        var outage = new PlannedOutage
        {
            Id = "OUT-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            // ValidateInput yukarıda null/boşluk olmadığını zaten doğruladı.
            Area = request.Area!.Trim(),
            StartsOn = request.StartsOn,
            EndsOn = request.EndsOn,
            PublicDescription = request.PublicDescription!.Trim(),
            InternalNote = string.IsNullOrWhiteSpace(request.InternalNote) ? null : request.InternalNote.Trim(),
            Status = OutageStatus.Scheduled,
            CreatedOn = DateTime.Now,
            CreatedByUserId = CurrentUserId
        };

        _context.PlannedOutages.Add(outage);
        await _context.SaveChangesAsync();

        await _notifications.NotifyRoleAsync(Role.Customer, "outage", "Planlı kesinti oluşturuldu",
            $"{outage.Area} · {outage.StartsOn:dd.MM.yyyy HH:mm} – {outage.EndsOn:HH:mm}",
            "/Customer/Home/Outages");

        await _audit.LogAsync(CurrentUserId,
            $"Planned outage created: {outage.Id} ({outage.Area}, {outage.StartsOn:yyyy-MM-dd HH:mm})", "Outages", ClientIp);

        return Ok(new OutageWriteResponse { Id = outage.Id, Area = outage.Area });
    }

    // Completed durumuna geçince açık atamaların kapatılması dahil.
    [Authorize(Roles = "Operations")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Edit(string id, EditOutageRequest request)
    {
        var outage = await _context.PlannedOutages.FirstOrDefaultAsync(o => o.Id == id);
        if (outage is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Detail = $"{id} kimlikli kesinti bulunamadı."
            });
        }

        if (outage.Status == OutageStatus.Cancelled)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{outage.Id} kesintisi iptal edildi ve artık düzenlenemez."
            });
        }

        if (ValidateInput(request.Area, request.StartsOn, request.EndsOn, request.PublicDescription) is string error)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = error });
        }

        if (request.Status == OutageStatus.Cancelled)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Bir kesintiyi iptal etmek için İptal işlemini kullanın — bir sebep kaydeder."
            });
        }

        var windowChanged = outage.StartsOn != request.StartsOn || outage.EndsOn != request.EndsOn;

        // ValidateInput yukarıda null/boşluk olmadığını zaten doğruladı.
        outage.Area = request.Area!.Trim();
        outage.StartsOn = request.StartsOn;
        outage.EndsOn = request.EndsOn;
        outage.PublicDescription = request.PublicDescription!.Trim();
        outage.InternalNote = string.IsNullOrWhiteSpace(request.InternalNote) ? null : request.InternalNote.Trim();
        outage.Status = request.Status;

        if (request.Status == OutageStatus.Completed)
        {
            await EndAllActiveAssignmentsAsync(outage.Id, "Outage completed.", HttpContext.RequestAborted);
        }

        await _context.SaveChangesAsync();

        if (windowChanged)
        {
            await _notifications.NotifyRoleAsync(Role.Customer, "outage", "Planlı kesinti yeniden planlandı",
                $"{outage.Area} · yeni saat {outage.StartsOn:dd.MM.yyyy HH:mm} – {outage.EndsOn:HH:mm}",
                "/Customer/Home/Outages");
        }

        await _audit.LogAsync(CurrentUserId, $"Planned outage edited: {outage.Id}", "Outages", ClientIp);

        return Ok(new OutageWriteResponse { Id = outage.Id, Area = outage.Area });
    }

    // İptal, silme değildir: kayıt korunur, açık atamalar kapatılır.
    [Authorize(Roles = "Operations")]
    [HttpPost("{id}/cancel")]
    public async Task<IActionResult> Cancel(string id, CancelOutageRequest request)
    {
        var outage = await _context.PlannedOutages.FirstOrDefaultAsync(o => o.Id == id);
        if (outage is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Detail = $"{id} kimlikli kesinti bulunamadı."
            });
        }

        if (outage.Status == OutageStatus.Cancelled)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{outage.Id} kesintisi zaten iptal edilmiş."
            });
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "İptal sebebi zorunludur."
            });
        }

        outage.Status = OutageStatus.Cancelled;
        outage.CancelledOn = DateTime.Now;
        outage.CancellationReason = request.Reason.Trim();

        await EndAllActiveAssignmentsAsync(outage.Id, "Outage cancelled.", HttpContext.RequestAborted);
        await _context.SaveChangesAsync();

        await _notifications.NotifyRoleAsync(Role.Customer, "outage", "Planlı kesinti iptal edildi",
            $"{outage.Area} · {outage.StartsOn:dd.MM.yyyy} artık gerçekleşmeyecek.",
            "/Customer/Home/Outages");

        await _audit.LogAsync(CurrentUserId,
            $"Planned outage cancelled: {outage.Id} ({outage.CancellationReason})", "Outages", ClientIp);

        return Ok(new OutageWriteResponse { Id = outage.Id, Area = outage.Area });
    }

    // Kalıcı silme yalnızca hatalı kayıt içindir; duyurulmuş kesinti Cancel edilir.
    [Authorize(Roles = "Operations")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var outage = await _context.PlannedOutages.FirstOrDefaultAsync(o => o.Id == id);
        if (outage is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Detail = $"{id} kimlikli kesinti bulunamadı."
            });
        }

        _context.PlannedOutages.Remove(outage);   // atamalar cascade ile silinir
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId,
            $"Planned outage deleted: {outage.Id} ({outage.Area})", "Outages", ClientIp);

        return Ok(new OutageWriteResponse { Id = outage.Id, Area = outage.Area });
    }

    // Aynı ekibin iki kez atanması hem burada hem DB'deki filtreli unique index ile engellenir.
    [Authorize(Roles = "Operations")]
    [HttpPost("{id}/assign-team")]
    public async Task<IActionResult> AssignTeam(string id, AssignTeamRequest request)
    {
        var outage = await _context.PlannedOutages.FirstOrDefaultAsync(o => o.Id == id);
        if (outage is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Detail = $"{id} kimlikli kesinti bulunamadı."
            });
        }

        if (outage.Status is OutageStatus.Cancelled or OutageStatus.Completed)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{outage.Id} kesintisi kapalı — yeni ekip atanamaz."
            });
        }

        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == request.TeamId);
        if (team is null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Seçilen ekip bulunamadı."
            });
        }

        var alreadyActive = await _context.OutageAssignments
            .AnyAsync(a => a.OutageId == outage.Id && a.Team == team.Name && a.EndedOn == null);
        if (alreadyActive)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"{team.Name} zaten {outage.Id} kesintisine atanmış."
            });
        }

        _context.OutageAssignments.Add(new OutageAssignment
        {
            OutageId = outage.Id,
            Team = team.Name,
            EmployeeId = null,
            AssignedOn = DateTime.Now
        });
        await _context.SaveChangesAsync();

        foreach (var userId in await FieldUserIdsForTeamAsync(team.Name))
        {
            await _notifications.NotifyUserAsync(userId, "outage", "Planlı iş atandı",
                $"{outage.Id} · {outage.Area} · {outage.StartsOn:dd.MM.yyyy HH:mm}",
                $"/Field/PlannedWork/Details/{outage.Id}");
        }

        await _audit.LogAsync(CurrentUserId,
            $"Team '{team.Name}' assigned to planned outage {outage.Id}", "Outages", ClientIp);

        return Ok(new AssignmentActionResponse { OutageId = outage.Id, TeamName = team.Name });
    }

    // Rotası ayrı ama controller aynı: FieldUserIdsForTeamAsync AssignTeam ile paylaşılıyor.
    [Authorize(Roles = "Operations")]
    [HttpPost("/api/outage-assignments/{id}/end")]
    public async Task<IActionResult> EndAssignment(int id)
    {
        var assignment = await _context.OutageAssignments.FirstOrDefaultAsync(a => a.Id == id);
        if (assignment is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Detail = $"{id} kimlikli atama bulunamadı."
            });
        }

        if (assignment.EndedOn != null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Bu atama zaten kapatılmış."
            });
        }

        assignment.EndedOn = DateTime.Now;
        assignment.EndNote = "Removed by Operations.";
        await _context.SaveChangesAsync();

        foreach (var userId in await FieldUserIdsForTeamAsync(assignment.Team))
        {
            await _notifications.NotifyUserAsync(userId, "outage", "Planlı iş kaldırıldı",
                $"Ekibiniz artık {assignment.OutageId} kesintisine atanmıyor.",
                "/Field/PlannedWork");
        }

        await _audit.LogAsync(CurrentUserId,
            $"Team '{assignment.Team}' removed from planned outage {assignment.OutageId}", "Outages", ClientIp);

        return Ok(new AssignmentActionResponse { OutageId = assignment.OutageId, TeamName = assignment.Team });
    }

    // Index+Details tek uçta. OutageAssignment'ta Outage navigasyonu yok, bu yüzden Join.
    [Authorize(Roles = "Field")]
    [HttpGet("field")]
    public async Task<IActionResult> GetForField()
    {
        var employee = await CurrentEmployeeAsync();
        var teamName = employee?.Team?.Name ?? "";

        var assignments = string.IsNullOrEmpty(teamName)
            ? new List<FieldAssignmentSummary>()
            : await _context.OutageAssignments
                .Where(a => a.Team == teamName)
                .Join(_context.PlannedOutages, a => a.OutageId, o => o.Id, (a, o) => new FieldAssignmentSummary
                {
                    OutageId = o.Id,
                    Area = o.Area,
                    StartsOn = o.StartsOn,
                    EndsOn = o.EndsOn,
                    PublicDescription = o.PublicDescription,
                    Status = o.Status.ToString(),
                    CancelledOn = o.CancelledOn,
                    AssignmentId = a.Id,
                    Team = a.Team,
                    AssignedOn = a.AssignedOn,
                    EndedOn = a.EndedOn,
                    EndNote = a.EndNote
                })
                .ToListAsync();

        return Ok(new FieldAssignmentsResponse { TeamName = teamName, Assignments = assignments });
    }

    // Field'ın kendi ucu: rol, denetim mesajı ve bildirim davranışı farklı.
    [Authorize(Roles = "Field")]
    [HttpPost("/api/outage-assignments/{id}/complete")]
    public async Task<IActionResult> CompleteAssignment(int id, CompleteAssignmentRequest request)
    {
        var employee = await CurrentEmployeeAsync();
        var teamName = employee?.Team?.Name ?? "";

        var assignment = await _context.OutageAssignments
            .FirstOrDefaultAsync(a => a.Id == id && a.Team == teamName && a.EndedOn == null);

        if (assignment is null)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Detail = $"{id} kimlikli atama bulunamadı."
            });
        }

        // Assignment bulunduysa teamName ve employee null olamaz.
        assignment.EndedOn = DateTime.Now;
        assignment.EndNote = string.IsNullOrWhiteSpace(request.Note)
            ? $"{employee!.Name} tarafından tamamlandı."
            : $"{request.Note.Trim()} — {employee!.Name}";

        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId,
            $"Planned work completed by team '{teamName}' on outage {assignment.OutageId}", "Outages", ClientIp);

        return Ok(new AssignmentActionResponse { OutageId = assignment.OutageId, TeamName = teamName });
    }
}
