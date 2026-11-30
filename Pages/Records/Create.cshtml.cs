
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace SecureRecordsSystem.Pages.Records;

[Authorize(Roles = "Administrator,Records Officer")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditService _auditService;

    public CreateModel(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        AuditService auditService)
    {
        _context = context;
        _userManager = userManager;
        _auditService = auditService;
    }

    [BindProperty]
    public RecordInput Input { get; set; } = new();

    public void OnGet()
    {
        Input.Status = "Draft";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var allowedStatuses = new[]
{
    "Draft",
    "Pending Review",
    "Active"
};

if (!allowedStatuses.Contains(Input.Status))
{
    ModelState.AddModelError(
        "Input.Status",
        "Please select a valid record status.");
}

if (!ModelState.IsValid)
{
    return Page();
}

        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        // Get the next unique number directly from SQL Server.
        var connection = _context.Database.GetDbConnection();
        bool openedConnection = connection.State != ConnectionState.Open;

        try
        {
            if (openedConnection)
            {
                await _context.Database.OpenConnectionAsync();
            }

            await using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT NEXT VALUE FOR dbo.RecordNumberSequence;";

            var nextNumber = Convert.ToInt64(
                await command.ExecuteScalarAsync());

            var recordNumber =
                $"REC-{DateTime.UtcNow.Year}-{nextNumber:D6}";

            var record = new Record
            {
                RecordNumber = recordNumber,
                Title = Input.Title.Trim(),
                Description = Input.Description?.Trim() ?? string.Empty,
                Category = Input.Category.Trim(),
                Department = Input.Department.Trim(),
                Status = Input.Status,
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow,
                IsArchived = false
            };

            _context.Records.Add(record);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(
                User,
                "Created",
                "Record",
                record.Id.ToString(),
                $"Created record {record.RecordNumber}: {record.Title}");

            TempData["SuccessMessage"] =
                $"Record {record.RecordNumber} was created successfully.";

            return RedirectToPage("./Index");
        }
        catch (Exception)
        {
            ModelState.AddModelError(
                string.Empty,
                "The record could not be created. Please try again.");

            return Page();
        }
        finally
        {
            if (openedConnection)
            {
                await _context.Database.CloseConnectionAsync();
            }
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
