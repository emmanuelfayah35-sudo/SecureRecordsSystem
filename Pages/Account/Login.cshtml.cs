
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public LoginModel(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    [BindProperty]
    public bool RememberMe { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string ErrorMessage { get; set; } = string.Empty;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) ||
            string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Please enter your email and password.";
            return Page();
        }

        var user = await _userManager.FindByEmailAsync(Email.Trim());

        if (user == null || !user.IsActive)
        {
            ErrorMessage = "Invalid email or password, or your account is inactive.";
            return Page();
        }

        if (!user.EmailConfirmed)
        {
            ErrorMessage = "Please confirm your email address before logging in.";
            return Page();
        }

        Microsoft.AspNetCore.Identity.SignInResult result;

        // First-time email 2FA activation:
        // Validate the password before changing the account's security settings.
        if (!user.TwoFactorEnabled)
        {
            var passwordCheck = await _signInManager.CheckPasswordSignInAsync(
                user,
                Password,
                lockoutOnFailure: true);

            if (passwordCheck.IsLockedOut)
            {
                ErrorMessage = "Your account is temporarily locked. Please try again later.";
                return Page();
            }

            if (passwordCheck.IsNotAllowed)
            {
                ErrorMessage = "You are not currently allowed to sign in. Please check your account status.";
                return Page();
            }

            if (!passwordCheck.Succeeded)
            {
                ErrorMessage = "Invalid email or password.";
                return Page();
            }

            var enableResult =
                await _userManager.SetTwoFactorEnabledAsync(user, true);

            if (!enableResult.Succeeded)
            {
                ErrorMessage = "Email two-factor authentication could not be enabled. Please contact the Administrator.";
                return Page();
            }

            // Password has already been checked. Start the pending 2FA sign-in.
            result = await _signInManager.PasswordSignInAsync(
                user,
                Password,
                RememberMe,
                lockoutOnFailure: false);
        }
        else
        {
            result = await _signInManager.PasswordSignInAsync(
                user,
                Password,
                RememberMe,
                lockoutOnFailure: true);
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToPage(
                "/Account/LoginWith2fa",
                new { ReturnUrl, RememberMe });
        }

        if (result.IsLockedOut)
        {
            ErrorMessage = "Your account is temporarily locked. Please try again later.";
        }
        else if (result.IsNotAllowed)
        {
            ErrorMessage = "You are not currently allowed to sign in. Please check your account status.";
        }
        else if (result.Succeeded)
        {
            await _signInManager.SignOutAsync();

            ErrorMessage = "Two-factor verification could not be started. Please try again.";
        }
        else
        {
            ErrorMessage = "Invalid email or password.";
        }

        return Page();
    }
}
