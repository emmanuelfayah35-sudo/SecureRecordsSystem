
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Records;

[Authorize(Roles = "Administrator,Manager,Records Officer,Auditor")]
public class ArchivedModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public ArchivedModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<Record> Records { get; set; } = new List<Record>();

    public async Task OnGetAsync()
    {
        Records = await _context.Records
            .AsNoTracking()
            .Include(r => r.CreatedByUser)
            .Where(r => r.IsArchived)
            .OrderByDescending(r => r.UpdatedAt)
            .ToListAsync();
    }
}
