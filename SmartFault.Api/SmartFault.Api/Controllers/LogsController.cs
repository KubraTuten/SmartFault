using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Entities;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Denetim kayıtları — salt okunur. CSV metnini Web kurar, burası kayıtları döndürür.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/logs")]
public class LogsController : ControllerBase
{
    private const int PageSize = 10;

    // Türkçe karakterler için aksan duyarsız arama.
    private const string SearchCollation = "Latin1_General_CI_AI";

    private readonly SmartFaultDbContext _context;
    private readonly IAuditService _audit;

    public LogsController(SmartFaultDbContext context, IAuditService audit)
    {
        _context = context;
        _audit = audit;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    private string ClientIp => Request.Headers.TryGetValue("X-Client-Ip", out var header) && header.Count > 0
        ? header[0] ?? ""
        : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";

    // Modül, başarı durumu ve arama metnine göre filtreli sayfalı liste.
    [HttpGet]
    public async Task<IActionResult> GetAll(string? module, bool? success, string? q, int page = 1)
    {
        var query = BuildQuery(module, success, q);

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var logs = await query
            .Include(l => l.User)
            .OrderByDescending(l => l.Timestamp)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var modules = await _context.Logs
            .Select(l => l.Module)
            .Distinct()
            .OrderBy(m => m)
            .ToListAsync();

        return Ok(new PagedLogsResponse
        {
            Items = logs.Select(ToSummary).ToList(),
            Page = page,
            TotalPages = totalPages,
            TotalCount = total,
            Modules = modules
        });
    }

    // CSV dışa aktarma için: sayfalama yok, aynı filtrelerle eşleşen tüm kayıtlar.
    [HttpGet("export")]
    public async Task<IActionResult> Export(string? module, bool? success, string? q)
    {
        var logs = await BuildQuery(module, success, q)
            .Include(l => l.User)
            .OrderByDescending(l => l.Timestamp)
            .ToListAsync();

        return Ok(logs.Select(ToSummary).ToList());
    }

    // Web'in ExportCsv action'ının kendi denetim kaydı.
    [HttpPost("export/audit")]
    public async Task<IActionResult> ExportAudit(LogsExportAuditRequest request)
    {
        await _audit.LogAsync(CurrentUserId,
            $"Audit log exported to CSV ({request.RowCount} rows)", "Logs", ClientIp);
        return Ok();
    }

    private IQueryable<LogEntry> BuildQuery(string? module, bool? success, string? q)
    {
        var query = _context.Logs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(module))
        {
            query = query.Where(l => l.Module == module);
        }

        if (success is bool wanted)
        {
            query = query.Where(l => l.Success == wanted);
        }

        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(l =>
                EF.Functions.Collate(l.Action, SearchCollation).Contains(term)
                || EF.Functions.Collate(l.IpAddress, SearchCollation).Contains(term)
                || (l.User != null && EF.Functions.Collate(l.User.Name, SearchCollation).Contains(term)));
        }

        return query;
    }

    private static LogEntrySummary ToSummary(LogEntry l) => new()
    {
        Id = l.Id,
        Timestamp = l.Timestamp,
        UserName = l.User?.Name,
        Action = l.Action,
        Module = l.Module,
        IpAddress = l.IpAddress,
        Success = l.Success
    };
}
