
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Records;

[Authorize(Roles = "Administrator,Manager,Records Officer,Employee,Auditor")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public IList<Record> Records { get; set; } = new List<Record>();

    public int TotalRecords { get; set; }

    public int ActiveRecords { get; set; }

    public int ArchivedRecords { get; set; }

    public string? SearchTerm { get; set; }

    public string? SelectedCategory { get; set; }

    public string? SelectedDepartment { get; set; }

    public string? SelectedStatus { get; set; }

    public List<string> Categories { get; set; } = new();

    public List<string> Departments { get; set; } = new();

    public async Task OnGetAsync(
        string? searchTerm,
        string? selectedCategory,
        string? selectedDepartment,
        string? selectedStatus)
    {
        SearchTerm = searchTerm?.Trim();
        SelectedCategory = selectedCategory;
        SelectedDepartment = selectedDepartment;
        SelectedStatus = selectedStatus;

        var query = _context.Records
            .AsNoTracking()
            .AsQueryable();

        // Employees can currently see only records they created.
        // This will be extended when record assignments are introduced.
        if (User.IsInRole("Employee"))
        {
            var userId = _userManager.GetUserId(User);

            query = query.Where(r => r.CreatedByUserId == userId);
        }

        TotalRecords = await query.CountAsync();

        ActiveRecords = await query.CountAsync(r =>
            !r.IsArchived && r.Status == "Active");

        ArchivedRecords = await query.CountAsync(r =>
            r.IsArchived);

        Categories = await query
            .Where(r => !r.IsArchived)
            .Select(r => r.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        Departments = await query
            .Where(r => !r.IsArchived)
            .Select(r => r.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

        var recordsQuery = query.Where(r => !r.IsArchived);

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            recordsQuery = recordsQuery.Where(r =>
                r.RecordNumber.Contains(SearchTerm) ||
                r.Title.Contains(SearchTerm) ||
                r.Category.Contains(SearchTerm));
        }

        if (!string.IsNullOrWhiteSpace(SelectedCategory))
        {
            recordsQuery = recordsQuery.Where(r =>
                r.Category == SelectedCategory);
        }

        if (!string.IsNullOrWhiteSpace(SelectedDepartment))
        {
            recordsQuery = recordsQuery.Where(r =>
                r.Department == SelectedDepartment);
        }

        if (!string.IsNullOrWhiteSpace(SelectedStatus))
        {
            recordsQuery = recordsQuery.Where(r =>
                r.Status == SelectedStatus);
        }

        Records = await recordsQuery
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }
}
