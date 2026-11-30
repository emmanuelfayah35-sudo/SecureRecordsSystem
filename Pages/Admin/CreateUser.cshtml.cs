
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Models;
using SecureRecordsSystem.Services;

namespace SecureRecordsSystem.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class CreateUserModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly EmailConfirmationService _emailConfirmationService;

    public CreateUserModel(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        EmailConfirmationService emailConfirmationService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _emailConfirmationService = emailConfirmationService;
    }

    [BindProperty]
    [Required(ErrorMessage = "Please enter the user's full name.")]
    public string FullName { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Please enter an email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Please select a role.")]
    public string SelectedRole { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Please enter a temporary password.")]
    [DataType(DataType.Password)]
    public string TemporaryPassword { get; set; } = string.Empty;

    public List<SelectListItem> AvailableRoles { get; set; } = new();

    public string Message { get; set; } = string.Empty;

    public async Task OnGetAsync()
    {
        await LoadRolesAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadRolesAsync();

        if (!ModelState.IsValid)
            return Page();

        string normalizedEmail = Email.Trim();

        if (await _userManager.FindByEmailAsync(normalizedEmail) != null)
        {
            ModelState.AddModelError(
                nameof(Email),
                "An account with this email address already exists.");

            return Page();
        }

        if (!await _roleManager.RoleExistsAsync(SelectedRole))
        {
            ModelState.AddModelError(
                nameof(SelectedRole),
                "The selected role is not valid.");

            return Page();
        }

        var newUser = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = FullName.Trim(),
            EmailConfirmed = false,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(
            newUser,
            TemporaryPassword);

        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return Page();
        }

        var roleResult = await _userManager.AddToRoleAsync(
            newUser,
            SelectedRole);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(newUser);

            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return Page();
        }

        try
        {
            await _emailConfirmationService.SendConfirmationEmailAsync(
                newUser,
                HttpContext);
        }
        catch (Exception)
        {
            Message =
                "The account was created and assigned its role, " +
                "but the confirmation email could not be sent. " +
                "Please check the email service before trying again.";

            return Page();
        }

        Message =
            "User account created successfully. " +
            "A confirmation email has been sent. " +
            "The user must confirm their email and change their temporary password.";

        ModelState.Clear();

        FullName = string.Empty;
        Email = string.Empty;
        SelectedRole = string.Empty;
        TemporaryPassword = string.Empty;

        return Page();
    }

    private async Task LoadRolesAsync()
    {
        AvailableRoles = await _roleManager.Roles
            .OrderBy(role => role.Name)
            .Select(role => new SelectListItem
            {
                Text = role.Name!,
                Value = role.Name!
            })
            .ToListAsync();
    }
}
