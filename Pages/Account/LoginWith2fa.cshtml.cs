
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;
using System.Text.Encodings.Web;

namespace SecureRecordsSystem.Pages.Account;

public class LoginWith2faModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly IMemoryCache _memoryCache;

    public LoginWith2faModel(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        IMemoryCache memoryCache)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _emailSender = emailSender;
        _memoryCache = memoryCache;
    }

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    [BindProperty]
    public bool RememberMe { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string ErrorMessage { get; set; } = string.Empty;

    public string MaskedEmail { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user == null)
            return RedirectToPage("/Account/Login");

        MaskedEmail = GetMaskedEmail(user.Email);

        return Page();
    }

    public async Task<IActionResult> OnPostSendCodeAsync()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user == null)
            return RedirectToPage("/Account/Login");

        MaskedEmail = GetMaskedEmail(user.Email);

        if (string.IsNullOrWhiteSpace(user.Email) || !user.EmailConfirmed)
        {
            ErrorMessage = "A confirmed email address is required for verification.";
            return Page();
        }

        string cacheKey = $"EmailOtpResend_{user.Id}";

        if (_memoryCache.TryGetValue(cacheKey, out _))
        {
            ErrorMessage = "Please wait 60 seconds before requesting another code.";
            return Page();
        }

        try
        {
            string verificationCode =
                await _userManager.GenerateTwoFactorTokenAsync(
                    user,
                    "EmailOtp");

            string safeCode = HtmlEncoder.Default.Encode(verificationCode);

            string emailMessage = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto;'>
                    <h2 style='color:#174ea6;'>Secure Records System</h2>
                    <p>Your two-factor verification code is:</p>
                    <div style='font-size:32px;font-weight:bold;
                                letter-spacing:8px;color:#174ea6;
                                padding:15px 0;'>
                        {safeCode}
                    </div>
                    <p>Enter this code on the verification page to complete your sign-in.</p>
                    <p>If you did not attempt to sign in, please contact your System Administrator.</p>
                    <p style='color:#777;font-size:12px;'>
                        This is an automated security message. Please do not reply.
                    </p>
                </div>";

            await _emailSender.SendEmailAsync(
                user.Email,
                "Your Secure Records System Verification Code",
                emailMessage);

            _memoryCache.Set(
                cacheKey,
                true,
                TimeSpan.FromSeconds(60));

            ErrorMessage = "A verification code has been sent to your registered email address.";
        }
        catch
        {
            ErrorMessage = "We could not send your verification code. Please try again shortly.";
        }

        return Page();
    }

   public async Task<IActionResult> OnPostVerifyAsync()
    {
        var user = await _signInManager.GetTwoFactorAuthenticationUserAsync();

        if (user == null)
            return RedirectToPage("/Account/Login");

        MaskedEmail = GetMaskedEmail(user.Email);

        if (string.IsNullOrWhiteSpace(Code))
        {
            ErrorMessage = "Please enter the verification code sent to your email.";
            return Page();
        }

        var result = await _signInManager.TwoFactorSignInAsync(
            "EmailOtp",
            Code.Trim(),
            RememberMe,
            rememberClient: false);

        if (result.Succeeded)
        {
            if (user.MustChangePassword)
                return RedirectToPage("/Account/ChangePassword");

            if (!string.IsNullOrWhiteSpace(ReturnUrl) &&
                Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }

            return RedirectToPage("/Index");
        }

        if (result.IsLockedOut)
        {
            ErrorMessage = "Your account is temporarily locked. Please try again later.";
        }
      else
{
    ErrorMessage = "Verification failed. The code may be incorrect, expired, or the verification provider may not be configured correctly.";
}

        return Page();
    }

    private static string GetMaskedEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return string.Empty;

        var parts = email.Split('@');

        if (parts.Length != 2)
            return "your registered email address";

        string username = parts[0];

        if (username.Length <= 2)
            return $"{username[0]}***@{parts[1]}";

        return $"{username[..2]}***@{parts[1]}";
    }
}
