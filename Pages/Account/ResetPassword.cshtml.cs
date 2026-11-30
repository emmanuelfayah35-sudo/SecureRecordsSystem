
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Account;

public class ResetPasswordModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ResetPasswordModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [BindProperty]
    public ResetPasswordInput Input { get; set; } = new();

    public bool IsValidRequest { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string? userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(token))
        {
            Message = "This password reset link is invalid or incomplete.";
            return Page();
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            Message = "This password reset link is invalid or has expired.";
            return Page();
        }

        try
        {
            var decodedToken = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(token));

            Input.UserId = userId;
            Input.Token = decodedToken;
            IsValidRequest = true;
        }
        catch (FormatException)
        {
            Message = "This password reset link is invalid or has expired.";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.UserId) ||
            string.IsNullOrWhiteSpace(Input.Token))
        {
            Message = "The password reset request is invalid.";
            return Page();
        }

        if (!ModelState.IsValid)
        {
            IsValidRequest = true;
            return Page();
        }

        var user = await _userManager.FindByIdAsync(Input.UserId);

        if (user == null || !user.IsActive)
        {
            Message = "This account cannot be used to reset a password.";
            return Page();
        }

        var result = await _userManager.ResetPasswordAsync(
            user,
            Input.Token,
            Input.Password);

        if (result.Succeeded)
        {
            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);

            Message = "Your password has been reset successfully. You can now sign in.";
            return RedirectToPage("/Account/Login", new { reset = "success" });
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        IsValidRequest = true;
        return Page();
    }

    public class ResetPasswordInput
    {
        public string UserId { get; set; } = string.Empty;

        public string Token { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 12)]
        [System.ComponentModel.DataAnnotations.DataType(
            System.ComponentModel.DataAnnotations.DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Compare(
            nameof(Password),
            ErrorMessage = "The passwords do not match.")]
        [System.ComponentModel.DataAnnotations.DataType(
            System.ComponentModel.DataAnnotations.DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
