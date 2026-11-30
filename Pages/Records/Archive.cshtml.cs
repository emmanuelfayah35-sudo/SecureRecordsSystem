
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Services;

namespace SecureRecordsSystem.Pages.Records;

[Authorize(Roles = "Administrator,Records Officer")]
public class ArchiveModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly AuditService _auditService;

    public ArchiveModel(
        ApplicationDbContext context,
        AuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var record = await _context.Records
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
            return NotFound();

        if (record.IsArchived)
        {
            TempData["ErrorMessage"] = "This record is already archived.";
            return RedirectToPage("./Index");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            record.IsArchived = true;
            record.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await _auditService.LogAsync(
                User,
                "Archived",
                "Record",
                record.Id.ToString(),
                $"Archived record {record.RecordNumber}.");

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                $"Record {record.RecordNumber} was archived successfully.";
        }
        catch
        {
            await transaction.RollbackAsync();

            TempData["ErrorMessage"] =
                "The record could not be archived. Please try again.";
        }

        return RedirectToPage("./Index");
    }
}
