using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Enums;
using SmartFault.Api.Helpers;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Arızalar — okuma, oluşturma/düzenleme, çözümleme ve ekip atama uçları.
// AssignTeam burada çünkü Fault ve WorkOrder tek bir iş işlemi oluşturuyor.
[ApiController]
[Route("api/faults")]
public class FaultsController : ControllerBase
{
    private const int PageSize = 10;

    private readonly SmartFaultDbContext _context;
    private readonly INotificationService _notifications;
    private readonly IAuditService _audit;
    private readonly IWorkOrderAssignmentService _assignments;

    public FaultsController(
        SmartFaultDbContext context, INotificationService notifications, IAuditService audit,
        IWorkOrderAssignmentService assignments)
    {
        _context = context;
        _notifications = notifications;
        _audit = audit;
        _assignments = assignments;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    private string ClientIp => ClientIpResolver.Resolve(HttpContext);

    // Arıza bildirim formunun doğrulama kuralları.
    private static string? ValidateInput(CreateFaultRequest request)
    {
        if (!FaultInputValidator.IsValidFaultId(request.Id))
        {
            return "Geçersiz arıza kimliği.";
        }

        if (FaultInputValidator.ValidatePhotoUrls(request.Id, request.PhotoUrls) is string photoError)
        {
            return photoError;
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return "Açıklama zorunludur.";
        }

        if (request.Description.Length > InputLimits.Description)
        {
            return "Açıklama çok uzun.";
        }

        if (string.IsNullOrWhiteSpace(request.Address))
        {
            return "Adres zorunludur.";
        }

        if (request.Address.Length > InputLimits.Address)
        {
            return "Adres çok uzun.";
        }

        if (string.IsNullOrWhiteSpace(request.ReporterPhone))
        {
            return "Telefon numarası zorunludur.";
        }

        // Geçerliyse kaydedilecek değer normalize edilmiş E.164 hâliyle değiştirilir.
        if (!PhoneNumber.TryNormalize(null, request.ReporterPhone, out var reporterPhone, out var phoneError))
        {
            return phoneError;
        }
        request.ReporterPhone = reporterPhone;

        if (!string.IsNullOrEmpty(request.ReporterName) && request.ReporterName.Length > InputLimits.Name)
        {
            return "İsim çok uzun.";
        }

        return null;
    }

    // Create ve CreateGuest'in ortak gövdesi. Geocoding Web'de yapılır.
    private async Task<IActionResult> CreateFaultAsync(CreateFaultRequest request, int? userId, string? reporterName, bool isGuest)
    {
        if (ValidateInput(request) is string error)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = error });
        }

        if (await _context.Faults.AnyAsync(f => f.Id == request.Id))
        {
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Detail = "Bu arıza kimliği zaten kullanılıyor." });
        }

        // Kategorisiz kayıt açılmaz: kategori boşsa ya da tabloda yoksa 400.
        var category = string.IsNullOrWhiteSpace(request.Category)
            ? null
            : await _context.Categories.FirstOrDefaultAsync(c => c.Name == request.Category);
        if (category == null)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Geçersiz kategori" });
        }

        // "Diğer" seçildiğinde arızanın açıklanabilmesi için yeterli bilgi istenir. Kategori aranırken
        // büyük/küçük harf ayrımı yapılmadığından kural istekteki metne değil bulunan kategoriye bakar.
        if (category.Name == FaultCategory.Other && request.Description!.Trim().Length < 20)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = $"\"{FaultCategory.Other}\" kategorisini seçtiğinizde arızayı daha ayrıntılı (en az bir cümle) açıklayın."
            });
        }

        var fault = new Fault
        {
            Id = request.Id,
            ReportedOn = DateTime.Now,
            UserId = userId,
            CategoryId = category.Id,
            // ValidateInput yukarıda null/boşluk olmadığını zaten doğruladı.
            Description = request.Description!.Trim(),
            Address = request.Address!.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ReporterName = (reporterName ?? "").Trim(),
            ReporterPhone = request.ReporterPhone!.Trim(),
            Priority = Priority.Medium,
            Status = FaultStatus.Reported,
            AssignedTeam = "Unassigned"
        };

        foreach (var url in request.PhotoUrls)
        {
            fault.Photos.Add(new FaultPhoto { FaultId = fault.Id, Url = url, UploadedOn = DateTime.Now });
        }

        _context.Faults.Add(fault);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException) when (_context.Faults.AsNoTracking().Any(f => f.Id == fault.Id))
        {
            // Ön kontrolle kayıt arasında aynı kimlik eklendiyse.
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Detail = "Bu arıza kimliği zaten kullanılıyor." });
        }

        var title = isGuest ? "Yeni arıza bildirildi (Misafir)" : "Yeni arıza bildirildi";
        var body = isGuest
            ? $"{fault.Id} · {category.Name} · {fault.Address}"
            : $"{fault.Id} · {category.Name} · bildiren: {fault.ReporterName}";

        await _notifications.NotifyRoleAsync(Role.Operations, "fault", title, body, $"/Operations/Faults/Details/{fault.Id}");

        await _audit.LogAsync(userId,
            isGuest ? $"Misafir arıza bildirdi: {fault.Id}" : $"Arıza bildirildi: {fault.Id}", "Faults", ClientIp);

        return Ok(new FaultWriteResponse { Id = fault.Id });
    }

    // ReporterName önceliği: JWT'deki isim, Customer'ın kendi girdiği isimden önce gelir.
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> Create(CreateFaultRequest request)
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var reporterName = User.FindFirst(ClaimTypes.Name)?.Value;
        if (string.IsNullOrWhiteSpace(reporterName))
        {
            reporterName = request.ReporterName;
        }

        return await CreateFaultAsync(request, userId, reporterName, isGuest: false);
    }

    // UserId hep null; ReporterName boşsa "Guest" kullanılır.
    [AllowAnonymous]
    [EnableRateLimiting("guest-report")]
    [HttpPost("guest")]
    public async Task<IActionResult> CreateGuest(CreateFaultRequest request)
    {
        var reporterName = string.IsNullOrWhiteSpace(request.ReporterName) ? "Guest" : request.ReporterName;
        return await CreateFaultAsync(request, null, reporterName, isGuest: true);
    }

    // Entity -> DTO. FieldController da kullandığı için internal.
    internal static FaultSummary ToSummary(Fault f) => new()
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

    // Customer'ın kendi arızaları; liste ilk fotoğrafı küçük resim olarak gösterir.
    [Authorize(Roles = "Customer")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var faults = await _context.Faults
            .Include(f => f.Category)
            .Include(f => f.Photos)
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.ReportedOn)
            .ToListAsync();

        return Ok(faults.Select(ToSummary).ToList());
    }

    // Operations arıza kayıt defteri — filtreli, sayfalı, fotoğrafsız.
    [Authorize(Roles = "Operations")]
    [HttpGet("operations")]
    public async Task<IActionResult> GetForOperations(string? category, Priority? priority, FaultStatus? status, int page = 1)
    {
        var query = _context.Faults.Include(f => f.Category).AsQueryable();

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(f => f.Category != null && f.Category.Name == category);
        }
        if (priority is Priority p)
        {
            query = query.Where(f => f.Priority == p);
        }
        if (status is FaultStatus s)
        {
            query = query.Where(f => f.Status == s);
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var faults = await query
            .OrderByDescending(f => f.ReportedOn)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return Ok(new PagedFaults
        {
            Items = faults.Select(ToSummary).ToList(),
            TotalCount = total,
            Page = page,
            TotalPages = totalPages
        });
    }

    // Dashboard haritası: sayfalanmaz, status verilmezse Resolved hariç tutulur.
    [Authorize(Roles = "Operations")]
    [HttpGet("map")]
    public async Task<IActionResult> GetForMap(string? category, Priority? priority, FaultStatus? status)
    {
        var query = _context.Faults.Include(f => f.Category).AsQueryable();

        query = status is not null
            ? query.Where(f => f.Status == status)
            : query.Where(f => f.Status != FaultStatus.Resolved);

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(f => f.Category != null && f.Category.Name == category);
        }
        if (priority is not null)
        {
            query = query.Where(f => f.Priority == priority);
        }

        var faults = await query.ToListAsync();

        return Ok(faults.Select(ToSummary).ToList());
    }

    // Customer/Operations ortak tekil uç. Başkasının arızası da NotFound döner.
    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var fault = await _context.Faults
            .Include(f => f.Category)
            .Include(f => f.Photos)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (fault is null)
        {
            return NotFound();
        }

        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;
        if (roleClaim == Role.Customer.ToString())
        {
            if (CurrentUserId is not int userId || fault.UserId != userId)
            {
                return NotFound();
            }
        }
        else if (roleClaim != Role.Operations.ToString())
        {
            return NotFound();
        }

        var summary = ToSummary(fault);

        // Reddedilen/iptal edilen iş emri arızayı meşgul etmez.
        summary.HasActiveWorkOrder = await _context.WorkOrders
            .AnyAsync(w => w.FaultId == fault.Id
                        && w.Status != WorkOrderStatus.Cancelled
                        && w.Status != WorkOrderStatus.Rejected);

        // HoldNote iç nottur, müşteriye taşınmaz.
        var onHold = await _context.WorkOrders
            .Where(w => w.FaultId == fault.Id && w.Status == WorkOrderStatus.OnHold)
            .OrderByDescending(w => w.OnHoldSince)
            .Select(w => new { w.HoldReason, w.OnHoldSince })
            .FirstOrDefaultAsync();

        summary.HoldReason = onHold?.HoldReason?.ToString();
        summary.HoldSince = onHold?.OnHoldSince;

        return Ok(summary);
    }

    // Arıza no + telefon ile arama. Telefon normalizasyonu Web'de yapılır.
    [AllowAnonymous]
    [EnableRateLimiting("guest-track")]
    [HttpGet("track")]
    public async Task<IActionResult> Track(string faultId, [FromQuery(Name = "candidate")] List<string> candidates)
    {
        if (string.IsNullOrWhiteSpace(faultId) || candidates.Count == 0)
        {
            return NotFound();
        }

        var fault = await _context.Faults
            .Include(f => f.Category)
            .FirstOrDefaultAsync(f => f.Id == faultId && candidates.Contains(f.ReporterPhone));

        if (fault is null)
        {
            return NotFound();
        }

        return Ok(ToSummary(fault));
    }

    // Geocoding burada yok; Web çözülmüş adres/koordinat gönderir.
    [Authorize(Roles = "Operations")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Edit(string id, EditFaultRequest request)
    {
        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == id);
        if (fault is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Address) || string.IsNullOrWhiteSpace(request.Description))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Adres ve açıklama zorunludur."
            });
        }

        if (request.Address.Length > InputLimits.Address || request.Description.Length > InputLimits.Description)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Bir veya daha fazla alan çok uzun."
            });
        }

        var oldLat = fault.Latitude;
        var oldLng = fault.Longitude;

        fault.CategoryId = request.CategoryId;
        fault.Priority = request.Priority;
        fault.Address = request.Address.Trim();
        fault.Description = request.Description.Trim();
        fault.Latitude = request.Latitude;
        fault.Longitude = request.Longitude;

        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Arıza düzenlendi: {fault.Id}", "Faults", ClientIp);

        // Konum gerçekten değiştiyse ayrı bir denetim kaydı yazılır.
        if (fault.Latitude != oldLat || fault.Longitude != oldLng)
        {
            var coordText = fault.Latitude is double cl && fault.Longitude is double cn
                ? FormattableString.Invariant($"{cl}, {cn}")
                : "temizlendi";
            await _audit.LogAsync(CurrentUserId, $"Arıza konumu güncellendi: {fault.Id} -> {coordText}", "Faults", ClientIp);
        }

        return Ok(new FaultWriteResponse { Id = fault.Id });
    }

    // Açık iş emri varsa devir atama servisinden geçer; yoksa yalnızca etiket ve durum değişir.
    [Authorize(Roles = "Operations")]
    [HttpPost("{id}/assign-team")]
    public async Task<IActionResult> AssignTeam(string id, AssignTeamRequest request)
    {
        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == id);
        if (fault is null)
        {
            return NotFound();
        }

        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == request.TeamId);
        if (team is null)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Seçilen ekip bulunamadı." });
        }

        var openOrder = await _context.WorkOrders
            .FirstOrDefaultAsync(w => w.FaultId == fault.Id
                                   && w.Status != WorkOrderStatus.Cancelled
                                   && w.Status != WorkOrderStatus.Rejected
                                   && w.Status != WorkOrderStatus.Completed);

        if (openOrder != null)
        {
            var target = await _context.Employees
                .Include(e => e.Team)
                .FirstOrDefaultAsync(e => e.TeamId == team.Id);

            if (target is null)
            {
                return BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Detail = $"{team.Name} ekibinde kayıtlı personel yok, bu yüzden {openOrder.Id} iş emri bu ekibe devredilemez."
                });
            }

            var result = await _assignments.TransferPrimaryAsync(openOrder.Id, target.Id,
                $"Arıza kayıtlarından {team.Name} ekibine yeniden atandı.");

            if (!result.Success)
            {
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = result.Message });
            }

            await _audit.LogAsync(CurrentUserId,
                $"'{team.Name}' ekibi {fault.Id} arızasına atandı ({openOrder.Id} iş emri devredildi)", "Faults", ClientIp);

            if (fault.UserId is int transferCustomerId)
            {
                await _notifications.NotifyUserAsync(transferCustomerId, "assign", "Arızanıza ekip atandı",
                    $"{team.Name}, {fault.Id} arızasına atandı.", $"/Customer/Faults/Details/{fault.Id}");
            }

            return Ok(new WorkOrderActionResponse
            {
                Id = fault.Id,
                Message = $"{team.Name}, {fault.Id} arızasına atandı. {result.Message}"
            });
        }

        fault.AssignedTeam = team.Name;
        if (fault.Status is FaultStatus.Reported or FaultStatus.Reviewed)
        {
            fault.Status = FaultStatus.Assigned;
        }

        await _context.SaveChangesAsync();

        if (fault.UserId is int customerUserId)
        {
            await _notifications.NotifyUserAsync(customerUserId, "assign", "Arızanıza ekip atandı",
                $"{team.Name}, {fault.Id} arızasına atandı.", $"/Customer/Faults/Details/{fault.Id}");
        }

        await _audit.LogAsync(CurrentUserId, $"'{team.Name}' ekibi {fault.Id} arızasına atandı", "Faults", ClientIp);

        return Ok(new WorkOrderActionResponse { Id = fault.Id, Message = $"{team.Name}, {fault.Id} arızasına atandı." });
    }

    [Authorize(Roles = "Operations")]
    [HttpPost("{id}/resolve")]
    public async Task<IActionResult> Resolve(string id)
    {
        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == id);
        if (fault is null)
        {
            return NotFound();
        }

        fault.Status = FaultStatus.Resolved;
        await _context.SaveChangesAsync();

        if (fault.UserId is int customerUserId)
        {
            await _notifications.NotifyUserAsync(customerUserId, "success", "Arıza giderildi",
                $"{fault.Id} numaralı arızanız giderildi olarak işaretlendi.", $"/Customer/Faults/Details/{fault.Id}");
        }

        await _audit.LogAsync(CurrentUserId, $"Arıza çözüldü: {fault.Id}", "Faults", ClientIp);

        return Ok(new FaultWriteResponse { Id = fault.Id });
    }

    // Bilerek bildirim/denetim kaydı yok.
    [Authorize(Roles = "Operations")]
    [HttpPost("{id}/accept-ai")]
    public async Task<IActionResult> AcceptAi(string id)
    {
        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == id);
        if (fault is null || fault.Ai is null)
        {
            return NotFound();
        }

        fault.Ai.Accepted = true;
        fault.Priority = fault.Ai.SuggestedPriority;
        fault.Status = FaultStatus.Reviewed;

        await _context.SaveChangesAsync();

        return Ok(new FaultWriteResponse { Id = fault.Id });
    }

    // Sahiplik ve Resolved şartı 404, yıldız kuralları 400 döner.
    [Authorize(Roles = "Customer")]
    [HttpPost("{id}/rate")]
    public async Task<IActionResult> SubmitRating(string id, SubmitRatingRequest request)
    {
        if (CurrentUserId is not int userId)
        {
            return Unauthorized();
        }

        var fault = await _context.Faults.FirstOrDefaultAsync(f => f.Id == id);
        if (fault is null || fault.UserId != userId || fault.Status != FaultStatus.Resolved)
        {
            return NotFound();
        }

        if (request.Rating is int stars)
        {
            if (stars < 1 || stars > 5)
            {
                return BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "Lütfen 1 ile 5 yıldız arasında bir puan seçin."
                });
            }

            fault.Rating = stars;
        }
        else if (fault.Rating is null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Lütfen önce bir yıldız puanı seçin."
            });
        }

        fault.RatingComment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        await _context.SaveChangesAsync();

        await _audit.LogAsync(userId,
            $"{fault.Id} arızası için hizmet puanlandı: {fault.Rating}/5", "Faults", ClientIp);

        return Ok(new FaultWriteResponse { Id = fault.Id });
    }
}
