
using Microsoft.AspNetCore.Identity;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Data;

public static class AdministratorSeeder
{
    public static async Task CreateAdministratorAsync(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration)
    {
        const string adminEmail = "emmanuelfayah35@gmail.com";
        const string adminRole = "Administrator";

        // Do not create the account if it already exists.
        var existingUser = await userManager.FindByEmailAsync(adminEmail);

        if (existingUser != null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, adminRole))
            {
                throw new InvalidOperationException(
                    "The configured Administrator email already exists " +
                    "but is not assigned the Administrator role. " +
                    "Please inspect the account manually.");
            }

            return;
        }

        // Retrieve the temporary password from User Secrets.
        string? temporaryPassword =
            configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(temporaryPassword))
        {
            throw new InvalidOperationException(
                "The Bootstrap Administrator password is missing " +
                "from User Secrets.");
        }

        // Confirm that the Administrator role exists.
        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            throw new InvalidOperationException(
                "The Administrator role does not exist.");
        }

        var administrator = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "System Administrator",
            EmailConfirmed = false,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(
            administrator,
            temporaryPassword);

        if (!createResult.Succeeded)
        {
            string errors = string.Join(
                "; ",
                createResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Administrator account creation failed: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(
            administrator,
            adminRole);

        if (!roleResult.Succeeded)
        {
            string errors = string.Join(
                "; ",
                roleResult.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Administrator role assignment failed: {errors}");
        }
    }
}
