
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages;

public class ConfirmEmailModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ConfirmEmailModel> _logger;

    public bool Confirmed { get; set; }

    public string Message { get; set; } =
        "The confirmation link is invalid or has expired.";

    public ConfirmEmailModel(
        UserManager<ApplicationUser> userManager,
        ILogger<ConfirmEmailModel> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IActionResult> OnGetAsync(
        string? userId,
        string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(token))
        {
            return Page();
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return Page();
        }

        if (user.EmailConfirmed)
        {
            Confirmed = true;
            return Page();
        }

        try
        {
            byte[] decodedToken =
                WebEncoders.Base64UrlDecode(token);

            string originalToken =
                Encoding.UTF8.GetString(decodedToken);

            var result = await _userManager.ConfirmEmailAsync(
                user,
                originalToken);

            if (result.Succeeded)
            {
                Confirmed = true;

                _logger.LogInformation(
                    "Email confirmed for user {UserId}.",
                    user.Id);
            }
            else
            {
                _logger.LogWarning(
                    "Email confirmation failed for user {UserId}.",
                    user.Id);
            }
        }
        catch (FormatException)
        {
            _logger.LogWarning(
                "An invalid email confirmation token was received.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "An error occurred while confirming an email address.");
        }

        return Page();
    }
}
