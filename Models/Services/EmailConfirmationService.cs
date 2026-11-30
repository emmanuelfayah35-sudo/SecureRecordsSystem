
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Services;

public class EmailConfirmationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly LinkGenerator _linkGenerator;

    public EmailConfirmationService(
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        LinkGenerator linkGenerator)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _linkGenerator = linkGenerator;
    }

    public async Task SendConfirmationEmailAsync(
        ApplicationUser user,
        HttpContext httpContext)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new InvalidOperationException(
                "The user does not have an email address.");
        }

        if (user.EmailConfirmed)
        {
            return;
        }

        string token =
            await _userManager.GenerateEmailConfirmationTokenAsync(user);

        string encodedToken = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(token));

        string? confirmationUrl = _linkGenerator.GetUriByPage(
            httpContext,
            "/ConfirmEmail",
            values: new
            {
                userId = user.Id,
                token = encodedToken
            });

        if (string.IsNullOrWhiteSpace(confirmationUrl))
        {
            throw new InvalidOperationException(
                "Could not generate the email confirmation link.");
        }

        string htmlMessage = $"""
            <h2>Confirm Your Email Address</h2>
            <p>Hello {System.Net.WebUtility.HtmlEncode(user.FullName)},</p>
            <p>Please confirm your email address by clicking the link below:</p>
            <p>
                <a href="{System.Net.WebUtility.HtmlEncode(confirmationUrl)}">
                    Confirm My Email Address
                </a>
            </p>
            <p>If you did not expect this email, you can ignore it.</p>
            """;

        await _emailSender.SendEmailAsync(
            user.Email,
            "Confirm Your Secure Records System Email",
            htmlMessage);
    }
}
