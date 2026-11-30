
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;
using System.ComponentModel.DataAnnotations;

namespace SecureRecordsSystem.Pages.Records;

[Authorize(Roles = "Administrator,Records Officer")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly AuditService _auditService;

    public EditModel(
        ApplicationDbContext context,
        AuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    [BindProperty]
    public RecordInput Input { get; set; } = new();

    public Record? Record { get; set; }

    private static readonly string[] AllowedStatuses =
    {
        "Draft",
        "Pending Review",
        "Active"
    };

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Record = await _context.Records
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (Record == null)
            return NotFound();

        if (Record.IsArchived)
        {
            TempData["ErrorMessage"] =
                "Archived records cannot be edited.";

            return RedirectToPage("./Index");
        }

        Input = new RecordInput
        {
            Title = Record.Title,
            Description = Record.Description,
            Category = Record.Category,
            Department = Record.Department,
            Status = Record.Status
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        Record = await _context.Records
            .FirstOrDefaultAsync(r => r.Id == id);

        if (Record == null)
            return NotFound();

        if (Record.IsArchived)
        {
            TempData["ErrorMessage"] =
                "Archived records cannot be edited.";

            return RedirectToPage("./Index");
        }

        if (!AllowedStatuses.Contains(Input.Status))
        {
            ModelState.AddModelError(
                "Input.Status",
                "Please select a valid record status.");
        }

        if (!ModelState.IsValid)
            return Page();

        var changes = new List<string>();

        if (Record.Title != Input.Title.Trim())
            changes.Add("Title");

        if (Record.Description != (Input.Description?.Trim() ?? string.Empty))
            changes.Add("Description");

        if (Record.Category != Input.Category.Trim())
            changes.Add("Category");

        if (Record.Department != Input.Department.Trim())
            changes.Add("Department");

        if (Record.Status != Input.Status)
            changes.Add("Status");

        if (changes.Count == 0)
        {
            TempData["SuccessMessage"] =
                "No changes were made to the record.";

            return RedirectToPage("./Details", new { id });
        }

        Record.Title = Input.Title.Trim();
        Record.Description = Input.Description?.Trim() ?? string.Empty;
        Record.Category = Input.Category.Trim();
        Record.Department = Input.Department.Trim();
        Record.Status = Input.Status;
        Record.UpdatedAt = DateTime.UtcNow;

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(
                User,
                "Updated",
                "Record",
                Record.Id.ToString(),
                $"Updated record {Record.RecordNumber}. Changed fields: {string.Join(", ", changes)}.");

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                $"Record {Record.RecordNumber} was updated successfully.";

            return RedirectToPage("./Details", new { id });
        }
        catch
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "The record could not be updated. Please try again.");

            return Page();
        }
    }

    public class RecordInput
    {
        [Required(ErrorMessage = "Please enter the record title.")]
        [StringLength(200)]
        [Display(Name = "Record Title")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the record category.")]
        [StringLength(100)]
        [Display(Name = "Category")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter the department.")]
        [StringLength(100)]
        [Display(Name = "Department")]
        public string Department { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Draft";
    }
}
