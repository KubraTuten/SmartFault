using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFault.Api.Dtos;
using SmartFault.Api.Data;

namespace SmartFault.Api.Controllers;

// Global arama — 4 sorgu tek yanıtta birleşir.
[Authorize(Roles = "Operations")]
[ApiController]
[Route("api/search")]
public class SearchController : ControllerBase
{
    // Arama sonuçlarının tek sorguda aşırı büyümesini önler.
    private const int MaxResults = 50;

    // Türkçe karakterler için aksan duyarsız arama.
    private const string SearchCollation = "Latin1_General_CI_AI";

    private readonly SmartFaultDbContext _context;

    public SearchController(SmartFaultDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        var term = q?.Trim() ?? "";

        if (term.Length == 0)
        {
            return Ok(new SearchResults());
        }

        var faults = await _context.Faults
            .Include(f => f.Category)
            .Where(f => EF.Functions.Collate(f.Id, SearchCollation).Contains(term)
                     || EF.Functions.Collate(f.Address, SearchCollation).Contains(term)
                     || EF.Functions.Collate(f.Description, SearchCollation).Contains(term)
                     || EF.Functions.Collate(f.AssignedTeam, SearchCollation).Contains(term)
                     || (f.Category != null
                         && EF.Functions.Collate(f.Category.Name, SearchCollation).Contains(term)))
            .OrderByDescending(f => f.ReportedOn)
            .Take(MaxResults)
            .ToListAsync();

        var workOrders = await _context.WorkOrders
            .Where(w => EF.Functions.Collate(w.Id, SearchCollation).Contains(term)
                     || EF.Functions.Collate(w.Location, SearchCollation).Contains(term)
                     || EF.Functions.Collate(w.Team, SearchCollation).Contains(term)
                     || EF.Functions.Collate(w.FaultId, SearchCollation).Contains(term))
            .OrderByDescending(w => w.CreatedOn)
            .Take(MaxResults)
            .ToListAsync();

        var employees = await _context.Employees
            .Include(e => e.Team)
            .Where(e => EF.Functions.Collate(e.Name, SearchCollation).Contains(term)
                     || EF.Functions.Collate(e.RoleTitle, SearchCollation).Contains(term)
                     || EF.Functions.Collate(e.Phone, SearchCollation).Contains(term)
                     || (e.Team != null && EF.Functions.Collate(e.Team.Name, SearchCollation).Contains(term)))
            .OrderBy(e => e.Name)
            .Take(MaxResults)
            .ToListAsync();

        var teams = await _context.Teams
            .Where(t => EF.Functions.Collate(t.Name, SearchCollation).Contains(term))
            .OrderBy(t => t.Name)
            .Take(MaxResults)
            .ToListAsync();

        return Ok(new SearchResults
        {
            Faults = faults.Select(f => new SearchFaultResult
            {
                Id = f.Id,
                CategoryName = f.Category?.Name,
                Address = f.Address
            }).ToList(),

            WorkOrders = workOrders.Select(w => new WorkOrderListItem
            {
                Id = w.Id,
                Team = w.Team,
                Location = w.Location,
                Priority = w.Priority.ToString(),
                Status = w.Status.ToString()
            }).ToList(),

            Employees = employees.Select(e => new SearchEmployeeResult
            {
                Id = e.Id,
                Name = e.Name,
                RoleTitle = e.RoleTitle,
                Team = e.Team?.Name,
                Status = e.Status.ToString()
            }).ToList(),

            Teams = teams.Select(t => new TeamSummary { Id = t.Id, Name = t.Name }).ToList()
        });
    }
}
