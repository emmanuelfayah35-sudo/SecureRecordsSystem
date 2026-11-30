
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Account;

[Authorize]
public class ChangePasswordModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public ChangePasswordModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty]
    public string CurrentPassword { get; set; } = string.Empty;

    [BindProperty]
    public string NewPassword { get; set; } = string.Empty;

    [BindProperty]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (!user.MustChangePassword)
            return RedirectToPage("/Index");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (!user.MustChangePassword)
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(CurrentPassword) ||
            string.IsNullOrWhiteSpace(NewPassword) ||
            string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            Message = "Please complete all password fields.";
            return Page();
        }

        if (NewPassword != ConfirmPassword)
        {
            Message = "The new passwords do not match.";
            return Page();
        }

        var result = await _userManager.ChangePasswordAsync(
            user,
            CurrentPassword,
            NewPassword);

        if (!result.Succeeded)
        {
            Message = string.Join(
                " ",
                result.Errors.Select(error => error.Description));

            return Page();
        }

        user.MustChangePassword = false;

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            Message = "Password changed, but account setup could not be completed. Please contact the Administrator.";
            return Page();
        }

        await _signInManager.RefreshSignInAsync(user);

// Require authenticator setup before entering the system.
return RedirectToPage("/Index");
    }
}
