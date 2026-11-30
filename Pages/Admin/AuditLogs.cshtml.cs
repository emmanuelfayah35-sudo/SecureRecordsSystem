
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Admin;

[Authorize(Roles = "Administrator,Manager,Auditor")]
public class AuditLogsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public AuditLogsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public int TotalEntries { get; set; }

    public string? SearchTerm { get; set; }

    public string? SelectedAction { get; set; }

    public List<string> AvailableActions { get; set; } = new();

    public async Task OnGetAsync(string? searchTerm, string? selectedAction)
    {
        SearchTerm = searchTerm?.Trim();
        SelectedAction = selectedAction;

        var query = _context.AuditLogs
            .AsNoTracking()
            .AsQueryable();

        TotalEntries = await query.CountAsync();

        AvailableActions = await query
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            query = query.Where(a =>
                a.UserName.Contains(SearchTerm) ||
                a.Action.Contains(SearchTerm) ||
                a.EntityType.Contains(SearchTerm) ||
                a.EntityId.Contains(SearchTerm) ||
                a.Details.Contains(SearchTerm));
        }

        if (!string.IsNullOrWhiteSpace(SelectedAction))
        {
            query = query.Where(a => a.Action == SelectedAction);
        }

        AuditLogs = await query
            .OrderByDescending(a => a.Timestamp)
            .Take(500)
            .ToListAsync();
    }
}
