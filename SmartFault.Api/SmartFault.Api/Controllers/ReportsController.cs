using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;
using SmartFault.Api.Enums;
using SmartFault.Api.Services;

namespace SmartFault.Api.Controllers;

// Dashboard ve Reports istatistikleri; CSV export'ların denetim kayıtları da burada.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly SmartFaultDbContext _context;
    private readonly IAuditService _audit;

    public ReportsController(SmartFaultDbContext context, IAuditService audit)
    {
        _context = context;
        _audit = audit;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    private string ClientIp => Request.Headers.TryGetValue("X-Client-Ip", out var header) && header.Count > 0
        ? header[0] ?? ""
        : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";

    // Web'in Reports/ExportCsv'sinin kendi denetim kaydı.
    [HttpPost("export/audit")]
    public async Task<IActionResult> ExportAudit(ReportsExportAuditRequest request)
    {
        await _audit.LogAsync(CurrentUserId,
            $"Reports exported to CSV (aralık: {request.RangeLabel})", "Reports", ClientIp);
        return Ok();
    }

    // Operations Home/ExportCsv'sinin kendi denetim kaydı.
    [HttpPost("dashboard-export/audit")]
    public async Task<IActionResult> DashboardExportAudit()
    {
        await _audit.LogAsync(CurrentUserId, "Dashboard exported to CSV", "Dashboard", ClientIp);
        return Ok();
    }

    // since: yalnızca o tarihten sonra bildirilen arızalar sayılır, null = tüm zamanlar.
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(DateTime? since = null)
    {
        // Beş sayaç tek SQL sorgusunda veritabanında hesaplanır.
        var summary = await _context.Faults
            .Where(f => since == null || f.ReportedOn >= since)
            .GroupBy(f => 1)
            .OrderBy(g => g.Key)
            .Select(g => new FaultSummaryResponse
            {
                Total = g.Count(),
                Open = g.Count(f => f.Status != FaultStatus.Resolved),
                Critical = g.Count(f => f.Priority == Priority.Critical && f.Status != FaultStatus.Resolved),
                InProgress = g.Count(f => f.Status == FaultStatus.InProgress),
                Resolved = g.Count(f => f.Status == FaultStatus.Resolved)
            })
            .FirstOrDefaultAsync();

        // Tablo boşsa GroupBy hiç satır üretmez.
        return Ok(summary ?? new FaultSummaryResponse());
    }

    [HttpGet("trend/daily")]
    public async Task<IActionResult> GetTrendByDay(int days)
    {
        var faults = await _context.Faults.Select(f => new { f.ReportedOn, f.Status }).ToListAsync();

        var labels = new List<string>();
        var reported = new List<int>();
        var resolved = new List<int>();

        var today = DateTime.Today;
        for (var i = days - 1; i >= 0; i--)
        {
            var day = today.AddDays(-i);
            var dayFaults = faults.Where(f => f.ReportedOn.Date == day).ToList();

            labels.Add(day.ToString("ddd"));
            reported.Add(dayFaults.Count);
            // DB'de ResolvedOn yok; "o gün bildirilenlerden şu an Resolved olanlar" sayılıyor.
            resolved.Add(dayFaults.Count(f => f.Status == FaultStatus.Resolved));
        }

        return Ok(new FaultTrendResponse { Labels = labels.ToArray(), Reported = reported.ToArray(), Resolved = resolved.ToArray() });
    }

    [HttpGet("trend/monthly")]
    public async Task<IActionResult> GetTrendByMonth(int months)
    {
        var faults = await _context.Faults.Select(f => new { f.ReportedOn, f.Status }).ToListAsync();

        var labels = new List<string>();
        var reported = new List<int>();
        var resolved = new List<int>();

        var firstOfThisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        for (var i = months - 1; i >= 0; i--)
        {
            var month = firstOfThisMonth.AddMonths(-i);
            var monthFaults = faults.Where(f => f.ReportedOn.Year == month.Year && f.ReportedOn.Month == month.Month).ToList();

            labels.Add(month.ToString("MMM"));
            reported.Add(monthFaults.Count);
            resolved.Add(monthFaults.Count(f => f.Status == FaultStatus.Resolved));
        }

        return Ok(new FaultTrendResponse { Labels = labels.ToArray(), Reported = reported.ToArray(), Resolved = resolved.ToArray() });
    }

    [HttpGet("counts/category")]
    public async Task<IActionResult> GetCountsByCategory(DateTime? since = null)
    {
        var faults = await _context.Faults
            .Where(f => since == null || f.ReportedOn >= since)
            .Include(f => f.Category)
            .ToListAsync();

        var grouped = faults
            .GroupBy(f => f.Category?.Name ?? "Uncategorized")
            .Select(g => (Label: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count)
            .ToList();

        return Ok(new FaultCountsResponse
        {
            Labels = grouped.Select(g => g.Label).ToArray(),
            Counts = grouped.Select(g => g.Count).ToArray()
        });
    }

    [HttpGet("counts/priority")]
    public async Task<IActionResult> GetCountsByPriority(DateTime? since = null)
    {
        var faults = await _context.Faults
            .Where(f => since == null || f.ReportedOn >= since)
            .Select(f => f.Priority)
            .ToListAsync();

        // Sabit sıralama (Low..Critical) — sayı 0 olsa bile chart'ta her zaman aynı 4 dilim görünsün.
        var order = new[] { Priority.Low, Priority.Medium, Priority.High, Priority.Critical };
        var counts = order.Select(p => faults.Count(f => f == p)).ToArray();

        return Ok(new FaultCountsResponse { Labels = order.Select(p => p.ToString()).ToArray(), Counts = counts });
    }

    [HttpGet("team-performance")]
    public async Task<IActionResult> GetTeamPerformance()
    {
        var teams = await _context.Teams.OrderBy(t => t.Name).Select(t => t.Name).ToListAsync();

        // İş emri sayıları veritabanı tarafında gruplanıyor.
        var orderStats = await _context.WorkOrders
            .GroupBy(w => w.Team)
            .Select(g => new
            {
                Team = g.Key,
                Completed = g.Count(w => w.Status == WorkOrderStatus.Completed),
                // Reddedilen iş aktif sayılmaz, beklemedeki (OnHold) sayılır.
                Active = g.Count(w => w.Status != WorkOrderStatus.Completed
                                   && w.Status != WorkOrderStatus.Cancelled
                                   && w.Status != WorkOrderStatus.Rejected)
            })
            .ToListAsync();

        // Fault.AssignedTeam puanı ekibe bağlamaya yetiyor, yeni bir ilişki gerekmedi.
        var ratingStats = await _context.Faults
            .Where(f => f.Rating != null)
            .GroupBy(f => f.AssignedTeam)
            .Select(g => new
            {
                Team = g.Key,
                Avg = g.Average(f => (double)f.Rating!.Value),
                Count = g.Count()
            })
            .ToListAsync();

        var result = teams.Select(team =>
        {
            var orders = orderStats.FirstOrDefault(o => o.Team == team);
            var rating = ratingStats.FirstOrDefault(r => r.Team == team);
            return new TeamPerformanceRow
            {
                Team = team,
                Completed = orders?.Completed ?? 0,
                Active = orders?.Active ?? 0,
                AvgRating = rating is null ? null : Math.Round(rating.Avg, 1),
                RatedCount = rating?.Count ?? 0
            };
        }).ToList();

        return Ok(result);
    }
}
