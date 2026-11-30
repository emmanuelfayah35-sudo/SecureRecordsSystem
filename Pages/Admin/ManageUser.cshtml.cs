
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Routing;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;

namespace SecureRecordsSystem.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class ManageUserModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IEmailSender _emailSender;
    private readonly LinkGenerator _linkGenerator;

    private static readonly string[] AvailableRoles =
    {
        "Administrator",
        "Manager",
        "Records Officer",
        "Employee",
        "Auditor"
    };

    public ManageUserModel(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IEmailSender emailSender,
        LinkGenerator linkGenerator)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _emailSender = emailSender;
        _linkGenerator = linkGenerator;
    }

    public UserDetails? SelectedUser { get; set; }

    [BindProperty]
    public EditUserInput Input { get; set; } = new();

    [BindProperty]
    public string SelectedRole { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        await LoadUserAsync(user);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadUserAsync(user);
            return Page();
        }

        string newEmail = Input.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(newEmail);

        if (existingUser != null && existingUser.Id != user.Id)
        {
            ModelState.AddModelError(
                "Input.Email",
                "This email address is already being used by another account.");

            await LoadUserAsync(user);
            return Page();
        }

        user.FullName = Input.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber)
            ? null
            : Input.PhoneNumber.Trim();

        if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = newEmail;
            user.UserName = newEmail;
            user.EmailConfirmed = false;

            var emailResult = await _userManager.UpdateAsync(user);

            if (!emailResult.Succeeded)
            {
                foreach (var error in emailResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                await LoadUserAsync(user);
                return Page();
            }

            Message = "User information updated. The new email address must be confirmed before the user can sign in.";
        }
        else
        {
            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                await LoadUserAsync(user);
                return Page();
            }

            Message = "User information updated successfully.";
        }

        await LoadUserAsync(user);

        return Page();
    }

    public async Task<IActionResult> OnPostToggleStatusAsync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        string? currentUserId = _userManager.GetUserId(User);

        if (user.Id == currentUserId && user.IsActive)
        {
            TempData["ErrorMessage"] =
                "You cannot deactivate your own account.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        if (user.IsActive)
        {
            var isAdministrator =
                await _userManager.IsInRoleAsync(user, "Administrator");

            if (isAdministrator)
            {
                var administrators =
                    await _userManager.GetUsersInRoleAsync("Administrator");

                int activeAdministrators =
                    administrators.Count(admin => admin.IsActive);

                if (activeAdministrators <= 1)
                {
                    TempData["ErrorMessage"] =
                        "You cannot deactivate the last active Administrator.";

                    return RedirectToPage("/Admin/ManageUser", new { id });
                }
            }
        }

        user.IsActive = !user.IsActive;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] =
                "Unable to update the account status.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        TempData["SuccessMessage"] = user.IsActive
            ? "User account activated successfully."
            : "User account deactivated successfully.";

        return RedirectToPage("/Admin/ManageUser", new { id });
    }

    public async Task<IActionResult> OnPostChangeRoleAsync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (!AvailableRoles.Contains(SelectedRole))
        {
            TempData["ErrorMessage"] = "Please select a valid system role.";
            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        if (!await _roleManager.RoleExistsAsync(SelectedRole))
        {
            TempData["ErrorMessage"] =
                "The selected role does not exist.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        string? currentUserId = _userManager.GetUserId(User);

        var currentRoles = await _userManager.GetRolesAsync(user);

        if (user.Id == currentUserId && SelectedRole != "Administrator")
        {
            TempData["ErrorMessage"] =
                "You cannot remove your own Administrator role.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        bool currentlyAdministrator =
            currentRoles.Contains("Administrator");

        if (currentlyAdministrator &&
            user.IsActive &&
            SelectedRole != "Administrator")
        {
            var administrators =
                await _userManager.GetUsersInRoleAsync("Administrator");

            int activeAdministrators =
                administrators.Count(admin => admin.IsActive);

            if (activeAdministrators <= 1)
            {
                TempData["ErrorMessage"] =
                    "You cannot remove the Administrator role from the last active Administrator.";

                return RedirectToPage("/Admin/ManageUser", new { id });
            }
        }

        if (currentRoles.Count == 1 && currentRoles[0] == SelectedRole)
        {
            TempData["SuccessMessage"] =
                "The user already has this role.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        var removeResult =
            await _userManager.RemoveFromRolesAsync(user, currentRoles);

        if (!removeResult.Succeeded)
        {
            TempData["ErrorMessage"] =
                "Unable to remove the user's previous role.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        var addResult =
            await _userManager.AddToRoleAsync(user, SelectedRole);

        if (!addResult.Succeeded)
        {
            if (currentRoles.Count > 0)
                await _userManager.AddToRolesAsync(user, currentRoles);

            TempData["ErrorMessage"] =
                "The new role could not be assigned. The previous role assignment has been restored.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        TempData["SuccessMessage"] =
            $"User role successfully changed to {SelectedRole}.";

        return RedirectToPage("/Admin/ManageUser", new { id });
    }

    public async Task<IActionResult> OnPostSendPasswordResetAsync(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var user = await _userManager.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (!user.IsActive)
        {
            TempData["ErrorMessage"] =
                "A password reset cannot be sent to an inactive account.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            TempData["ErrorMessage"] =
                "This user does not have an email address.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }

        try
        {
            string token =
                await _userManager.GeneratePasswordResetTokenAsync(user);

            string encodedToken = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(token));

            string? resetUrl = _linkGenerator.GetUriByPage(
                HttpContext,
                page: "/Account/ResetPassword",
                values: new
                {
                    userId = user.Id,
                    token = encodedToken
                },
                scheme: Request.Scheme);

            if (string.IsNullOrWhiteSpace(resetUrl))
            {
                TempData["ErrorMessage"] =
                    "The password reset link could not be generated.";

                return RedirectToPage("/Admin/ManageUser", new { id });
            }

            string safeName = HtmlEncoder.Default.Encode(user.FullName);
            string safeUrl = HtmlEncoder.Default.Encode(resetUrl);

            string emailBody = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto;'>
                    <h2>Password Reset Request</h2>
                    <p>Hello {safeName},</p>
                    <p>An Administrator has requested a password reset for your account.</p>
                    <p>Click the button below to choose a new password:</p>
                    <p>
                        <a href='{safeUrl}'
                           style='display:inline-block;padding:12px 22px;
                                  background:#0866FF;color:white;
                                  text-decoration:none;border-radius:6px;'>
                            Reset My Password
                        </a>
                    </p>
                    <p>If you did not expect this email, you can ignore it.</p>
                    <p>This link is time-limited and can only be used once.</p>
                    <p>Secure Records System</p>
                </div>";

            await _emailSender.SendEmailAsync(
                user.Email,
                "Secure Records System - Password Reset",
                emailBody);

            TempData["SuccessMessage"] =
                "A password reset email has been sent to the user's registered email address.";
        }
        catch
        {
            TempData["ErrorMessage"] =
                "The password reset email could not be sent. Please check the email service and try again.";
        }

        return RedirectToPage("/Admin/ManageUser", new { id });
    }


public async Task<IActionResult> OnPostDeleteUserAsync(string? id)
{
    if (string.IsNullOrWhiteSpace(id))
        return NotFound();

    var user = await _userManager.FindByIdAsync(id);

    if (user == null)
        return NotFound();

    // Prevent an Administrator from deleting their own account.
    string? currentUserId = _userManager.GetUserId(User);

    if (user.Id == currentUserId)
    {
        TempData["ErrorMessage"] =
            "You cannot delete your own Administrator account.";

        return RedirectToPage("/Admin/ManageUser", new { id });
    }

    // Protect the last active Administrator.
    bool isAdministrator =
        await _userManager.IsInRoleAsync(user, "Administrator");

    if (isAdministrator && user.IsActive)
    {
        var administrators =
            await _userManager.GetUsersInRoleAsync("Administrator");

        int activeAdministrators =
            administrators.Count(admin => admin.IsActive);

        if (activeAdministrators <= 1)
        {
            TempData["ErrorMessage"] =
                "You cannot delete the last active Administrator.";

            return RedirectToPage("/Admin/ManageUser", new { id });
        }
    }

    // Delete the user through ASP.NET Core Identity.
    var result = await _userManager.DeleteAsync(user);

    if (!result.Succeeded)
    {
        TempData["ErrorMessage"] =
            "The user could not be deleted. Please try again.";

        return RedirectToPage("/Admin/ManageUser", new { id });
    }

    TempData["SuccessMessage"] =
        "The user account was successfully deleted.";

    return RedirectToPage("/Admin/Users");
}


    private async Task LoadUserAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        SelectedUser = new UserDetails
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            CreatedAt = user.CreatedAt,
            MustChangePassword = user.MustChangePassword,
            Roles = string.Join(", ", roles)
        };

        SelectedRole = roles.FirstOrDefault() ?? string.Empty;

        Input = new EditUserInput
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty
        };
    }

    public class EditUserInput
    {
        [Required(ErrorMessage = "Please enter the user's full name.")]
        [StringLength(150)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter an email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(30)]
        public string PhoneNumber { get; set; } = string.Empty;
    }

    public class UserDetails
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool EmailConfirmed { get; set; }
        public bool MustChangePassword { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Roles { get; set; } = string.Empty;
    }
}
