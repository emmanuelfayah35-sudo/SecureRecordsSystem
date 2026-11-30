
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecureRecordsSystem.Services;

namespace SecureRecordsSystem.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class BackupRestoreModel : PageModel
{
    private readonly BackupService _backupService;
    private readonly AuditService _auditService;
    private readonly ILogger<BackupRestoreModel> _logger;

    public BackupRestoreModel(
        BackupService backupService,
        AuditService auditService,
        ILogger<BackupRestoreModel> logger)
    {
        _backupService = backupService;
        _auditService = auditService;
        _logger = logger;
    }

    public List<BackupItem> Backups { get; set; } = new();

    public string BackupDirectory => _backupService.BackupDirectory;

    public string? SuccessMessage { get; set; }

    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        LoadBackups();
    }

    public async Task<IActionResult> OnPostCreateBackupAsync()
    {
        try
        {
            string backupPath =
                await _backupService.CreateBackupAsync();

            await _auditService.LogAsync(
                User,
                "Database Backup Created",
                "Database",
                "SecureRecordsDB",
                $"A database backup was created and verified: {Path.GetFileName(backupPath)}");

            TempData["SuccessMessage"] =
                $"Backup created and verified successfully: {Path.GetFileName(backupPath)}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database backup failed.");

            TempData["ErrorMessage"] =
                "The database backup could not be completed. Check the application logs for details.";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostVerifyBackupAsync(string backupPath)
    {
        try
        {
            await _backupService.VerifyBackupAsync(backupPath);

            await _auditService.LogAsync(
                User,
                "Database Backup Verified",
                "Database",
                "SecureRecordsDB",
                $"A database backup was verified: {Path.GetFileName(backupPath)}");

            TempData["SuccessMessage"] =
                $"Backup verified successfully: {Path.GetFileName(backupPath)}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Backup verification failed.");

            TempData["ErrorMessage"] =
                "Backup verification failed. Check the selected file and application logs.";
        }

        return RedirectToPage();
    }

    private void LoadBackups()
    {
        Backups = _backupService.GetAvailableBackups()
            .Select(file => new BackupItem
            {
                Name = file.Name,
                FullPath = file.FullName,
                Size = file.Length,
                Created = file.LastWriteTime
            })
            .ToList();

        SuccessMessage = TempData["SuccessMessage"]?.ToString();
        ErrorMessage = TempData["ErrorMessage"]?.ToString();
    }
}

public class BackupItem
{
    public string Name { get; set; } = string.Empty;

    public string FullPath { get; set; } = string.Empty;

    public long Size { get; set; }

    public DateTime Created { get; set; }
}
