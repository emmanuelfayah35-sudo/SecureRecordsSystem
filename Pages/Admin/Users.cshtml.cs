
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class UsersModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly string[] AvailableRoles =
    {
        "Administrator",
        "Manager",
        "Records Officer",
        "Employee",
        "Auditor"
    };

    public UsersModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public List<UserListItem> Users { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string SearchTerm { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string SelectedRole { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string SelectedStatus { get; set; } = string.Empty;

    public async Task OnGetAsync()
    {
        var users = await _userManager.Users
            .OrderBy(u => u.FullName)
            .ToListAsync();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            string userRoles = string.Join(", ", roles);

            // Search by full name or email.
            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                bool matchesName = user.FullName.Contains(
                    SearchTerm.Trim(),
                    StringComparison.OrdinalIgnoreCase);

                bool matchesEmail = (user.Email ?? string.Empty).Contains(
                    SearchTerm.Trim(),
                    StringComparison.OrdinalIgnoreCase);

                if (!matchesName && !matchesEmail)
                    continue;
            }

            // Filter by role.
            if (!string.IsNullOrWhiteSpace(SelectedRole))
            {
                if (!AvailableRoles.Contains(SelectedRole) ||
                    !roles.Contains(SelectedRole))
                {
                    continue;
                }
            }

            // Filter by account status.
            if (SelectedStatus == "Active" && !user.IsActive)
                continue;

            if (SelectedStatus == "Inactive" && user.IsActive)
                continue;

            Users.Add(new UserListItem
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive,
                EmailConfirmed = user.EmailConfirmed,
                CreatedAt = user.CreatedAt,
                Roles = userRoles
            });
        }
    }

    public class UserListItem
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public bool EmailConfirmed { get; set; }

        public DateTime CreatedAt { get; set; }

        public string Roles { get; set; } = string.Empty;
    }
}
