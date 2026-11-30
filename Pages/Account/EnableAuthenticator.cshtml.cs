
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;

namespace SecureRecordsSystem.Pages.Account;

[Authorize]
public class EnableAuthenticatorModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AuditService _auditService;

    public EnableAuthenticatorModel(
        UserManager<ApplicationUser> userManager,
        AuditService auditService)
    {
        _userManager = userManager;
        _auditService = auditService;
    }

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    public string SharedKey { get; set; } = string.Empty;

    public string AuthenticatorUri { get; set; } = string.Empty;

    public string ErrorMessage { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (user.TwoFactorEnabled)
            return RedirectToPage("/Index");

        await LoadAuthenticatorDetailsAsync(user);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (user.TwoFactorEnabled)
            return RedirectToPage("/Index");

        if (string.IsNullOrWhiteSpace(Code))
        {
            ErrorMessage = "Please enter the six-digit code from your authenticator app.";
            await LoadAuthenticatorDetailsAsync(user);
            return Page();
        }

        var verificationCode = Code
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty);

        var isValid = await _userManager.VerifyTwoFactorTokenAsync(
            user,
            TokenOptions.DefaultAuthenticatorProvider,
            verificationCode);

        if (!isValid)
        {
            ErrorMessage = "That code is invalid or expired. Please try again.";
            await LoadAuthenticatorDetailsAsync(user);
            return Page();
        }

        var result = await _userManager.SetTwoFactorEnabledAsync(user, true);

        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors.Select(e => e.Description));
            await LoadAuthenticatorDetailsAsync(user);
            return Page();
        }

        await _auditService.LogAsync(
            User,
            "Enabled",
            "TwoFactorAuthentication",
            user.Id,
            "User successfully enabled authenticator-based two-factor authentication.");

        TempData["SuccessMessage"] =
            "Two-factor authentication has been enabled successfully.";

        return RedirectToPage("/Index");
    }

    private async Task LoadAuthenticatorDetailsAsync(ApplicationUser user)
    {
        var key = await _userManager.GetAuthenticatorKeyAsync(user);

        if (string.IsNullOrWhiteSpace(key))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            key = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "Unable to generate an authenticator key for this account.");

        SharedKey = FormatKey(key);

        const string issuer = "Secure Records System";

        var email = user.Email ?? user.UserName ?? "user";

        var label = Uri.EscapeDataString($"{issuer}:{email}");
        var encodedIssuer = Uri.EscapeDataString(issuer);

        AuthenticatorUri =
            $"otpauth://totp/{label}?secret={key}&issuer={encodedIssuer}&digits=6";
    }

    private static string FormatKey(string key)
    {
        var result = new System.Text.StringBuilder();

        for (var i = 0; i < key.Length; i += 4)
        {
            if (i > 0)
                result.Append(' ');

            result.Append(key.Substring(i, Math.Min(4, key.Length - i)));
        }

        return result.ToString();
    }
}
