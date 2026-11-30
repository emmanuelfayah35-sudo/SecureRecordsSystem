
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Records;

[Authorize(Roles = "Administrator,Manager,Records Officer,Employee,Auditor")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DetailsModel(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public Record? Record { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var query = _context.Records
            .AsNoTracking()
            .Include(r => r.CreatedByUser)
            .Where(r => r.Id == id);

        // Employees may only view records they created.
        if (User.IsInRole("Employee"))
        {
            var userId = _userManager.GetUserId(User);

            query = query.Where(r => r.CreatedByUserId == userId);
        }

        Record = await query.FirstOrDefaultAsync();

        if (Record == null)
        {
            return NotFound();
        }

        return Page();
    }
}
