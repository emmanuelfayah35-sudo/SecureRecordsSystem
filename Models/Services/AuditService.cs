using Microsoft.AspNetCore.Identity;
using SecureRecordsSystem.Data;
using SecureRecordsSystem.Models;
using System.Security.Claims;

namespace SecureRecordsSystem.Services;

public class AuditService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuditService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task LogAsync(
        ClaimsPrincipal principal,
        string action,
        string entityType,
        string entityId,
        string details)
    {
        var user = await _userManager.GetUserAsync(principal);

        if (user == null)
        {
            throw new InvalidOperationException(
                "Cannot create an audit entry without an authenticated user.");
        }

        var auditLog = new AuditLog
        {
            UserId = user.Id,
            UserName = user.FullName,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();
    }
}