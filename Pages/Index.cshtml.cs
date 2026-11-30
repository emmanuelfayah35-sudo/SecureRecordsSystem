
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages;

[Authorize(Roles = "Administrator")]
public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public int TotalUsers { get; set; }

    public int ActiveUsers { get; set; }

    public int InactiveUsers { get; set; }

    public string AdministratorName { get; set; } = string.Empty;

    public async Task OnGetAsync()
    {
        var users = _userManager.Users;

        TotalUsers = await users.CountAsync();

        ActiveUsers = await users.CountAsync(u => u.IsActive);

        InactiveUsers = await users.CountAsync(u => !u.IsActive);

        var administrator = await _userManager.GetUserAsync(User);

        AdministratorName = administrator?.FullName ?? "Administrator";
    }
}
