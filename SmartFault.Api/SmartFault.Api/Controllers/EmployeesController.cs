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

// Personel + ekip CRUD. Login hesabı daveti burada değil, Web ayrıca çağırır.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/employees")]
public class EmployeesController : ControllerBase
{
    private const int PageSize = 10;

    private readonly SmartFaultDbContext _context;
    private readonly IAuditService _audit;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(SmartFaultDbContext context, IAuditService audit, ILogger<EmployeesController> logger)
    {
        _context = context;
        _audit = audit;
        _logger = logger;
    }

    // Gerçek son kullanıcı IP'si; Web X-Client-Ip başlığıyla iletir.
    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    private string ClientIp => ClientIpResolver.Resolve(HttpContext);

    // Personel listesi, sayfalama ve özet sayaçları tek yanıtta döner.
    [HttpGet]
    public async Task<IActionResult> GetAll(int page = 1)
    {
        var total = await _context.Employees.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await _context.Employees
            .Include(e => e.Team)
            .OrderBy(e => e.Team!.Name)
            .ThenBy(e => e.Name)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(e => new EmployeeListItem
            {
                Id = e.Id,
                Name = e.Name,
                Team = e.Team!.Name,
                RoleTitle = e.RoleTitle,
                Phone = e.Phone,
                Status = e.Status.ToString(),
                ActiveOrders = e.ActiveOrders,
                CompletedOrders = e.CompletedOrders,
                Email = _context.Users
                    .Where(u => u.EmployeeId == e.Id)
                    .Select(u => u.Email)
                    .FirstOrDefault()
            })
            .ToListAsync();

        var response = new PagedEmployeesResponse
        {
            Items = items,
            Page = page,
            TotalPages = totalPages,
            TotalCount = total,
            TeamCount = await _context.Employees.Select(e => e.TeamId).Distinct().CountAsync(),
            OnTaskCount = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.OnTask),
            AvailableCount = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Available),
            OfflineCount = await _context.Employees.CountAsync(e => e.Status == EmployeeStatus.Offline),
            ActiveOrdersSum = await _context.Employees.SumAsync(e => e.ActiveOrders)
        };

        return Ok(response);
    }

    // Login hesabı olmayan personel — Field kullanıcı eşleştirme açılır kutusu için.
    [HttpGet("unlinked")]
    public async Task<IActionResult> GetUnlinked()
    {
        var linkedIds = await _context.Users
            .Where(u => u.EmployeeId != null)
            .Select(u => u.EmployeeId)
            .ToListAsync();

        var unlinked = await _context.Employees
            .Include(e => e.Team)
            .Where(e => !linkedIds.Contains(e.Id))
            .OrderBy(e => e.Name)
            .Select(e => new UnlinkedEmployee { Id = e.Id, Name = e.Name, Team = e.Team!.Name })
            .ToListAsync();

        return Ok(unlinked);
    }

    // Yarışta unique index tek kaydı korur; kaybeden istek mevcut ekibi kullanır.
    private async Task<int> GetOrCreateTeamIdAsync(string teamName)
    {
        var name = teamName.Trim();
        var existing = await _context.Teams.FirstOrDefaultAsync(t => t.Name == name);
        if (existing != null)
        {
            return existing.Id;
        }

        var team = new Team { Name = name };
        _context.Teams.Add(team);

        try
        {
            await _context.SaveChangesAsync();
            return team.Id;
        }
        catch (DbUpdateException)
        {
            _context.Entry(team).State = EntityState.Detached;

            var winner = await _context.Teams.FirstOrDefaultAsync(t => t.Name == name);
            if (winner != null)
            {
                _logger.LogInformation(
                    "Concurrent create for team {TeamName} resolved by reusing the existing row.", name);
                return winner.Id;
            }

            throw;
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Team) || string.IsNullOrWhiteSpace(request.Phone))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Ad, ekip ve telefon zorunludur." });
        }

        var name = request.Name.Trim();
        var team = request.Team.Trim();
        var roleTitle = request.RoleTitle ?? "";

        if (name.Length > InputLimits.Name || team.Length > InputLimits.TeamName
            || roleTitle.Length > InputLimits.RoleTitle || request.Phone.Length > InputLimits.Phone)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bir veya daha fazla alan çok uzun." });
        }

        if (!PhoneNumber.TryNormalize(null, request.Phone, out var phone, out var phoneError))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = phoneError });
        }

        var employee = new Employee
        {
            Name = name,
            TeamId = await GetOrCreateTeamIdAsync(team),
            RoleTitle = roleTitle,
            Phone = phone,
            Status = EmployeeStatus.Available,
            ActiveOrders = 0,
            CompletedOrders = 0
        };

        _context.Employees.Add(employee);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to create employee record.");
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Personel kaydedilemedi. Lütfen tekrar deneyin." });
        }

        await _audit.LogAsync(CurrentUserId, $"Personel eklendi: {employee.Name} (Ekip: {team})", "Teams", ClientIp);

        return Ok(new EmployeeWriteResponse { Id = employee.Id });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Edit(int id, EditEmployeeRequest request)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Team) || string.IsNullOrWhiteSpace(request.Phone))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Ad, ekip ve telefon zorunludur." });
        }

        var name = request.Name.Trim();
        var team = request.Team.Trim();
        var roleTitle = request.RoleTitle ?? "";

        if (name.Length > InputLimits.Name || team.Length > InputLimits.TeamName
            || roleTitle.Length > InputLimits.RoleTitle || request.Phone.Length > InputLimits.Phone)
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = "Bir veya daha fazla alan çok uzun." });
        }

        if (!PhoneNumber.TryNormalize(null, request.Phone, out var phone, out var phoneError))
        {
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Detail = phoneError });
        }

        employee.Name = name;
        employee.TeamId = await GetOrCreateTeamIdAsync(team);
        employee.RoleTitle = roleTitle;
        employee.Phone = phone;
        employee.Status = request.Status;

        // Bağlı login hesabı varsa adı/telefonu senkron tutar.
        var linkedUser = await _context.Users.FirstOrDefaultAsync(u => u.EmployeeId == id);
        if (linkedUser != null)
        {
            linkedUser.Name = name;
            linkedUser.Phone = phone;
        }

        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Personel düzenlendi: {employee.Name} (Ekip: {team})", "Teams", ClientIp);

        return Ok(new EmployeeWriteResponse { Id = employee.Id });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null)
        {
            return NotFound();
        }

        // Bağlı hesap silinmez, bağlantı koparılıp pasife alınır (geçmiş korunsun).
        var linkedUser = await _context.Users.FirstOrDefaultAsync(u => u.EmployeeId == id);
        if (linkedUser != null)
        {
            linkedUser.EmployeeId = null;
            linkedUser.Active = false;
        }

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync();

        await _audit.LogAsync(CurrentUserId, $"Personel silindi: {employee.Name}", "Teams", ClientIp);

        return Ok();
    }
}
