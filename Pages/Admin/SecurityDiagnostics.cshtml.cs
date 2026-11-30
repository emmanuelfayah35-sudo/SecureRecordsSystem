
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class SecurityDiagnosticsModel : PageModel
{
    private const string PepperPrefix = "P1:";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;

    public SecurityDiagnosticsModel(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _configuration = configuration;
    }

    public int TotalAccounts { get; set; }

    public int AccountsWithPasswordHashes { get; set; }

    public int PepperProtectedAccounts { get; set; }

    public int LegacyAccounts { get; set; }

    public int SaltProtectedAccounts { get; set; }

    public int UnrecognizedHashes { get; set; }

    public bool PepperConfigured { get; set; }

    public bool PasswordProtectionHealthy =>
        PepperConfigured &&
        AccountsWithPasswordHashes == TotalAccounts &&
        PepperProtectedAccounts == AccountsWithPasswordHashes &&
        UnrecognizedHashes == 0;

    public async Task OnGetAsync()
    {
        PepperConfigured = IsPepperConfigured();

        var users = await _userManager.Users
            .AsNoTracking()
            .Select(user => user.PasswordHash)
            .ToListAsync();

        TotalAccounts = users.Count;

        foreach (string? passwordHash in users)
        {
            if (string.IsNullOrWhiteSpace(passwordHash))
            {
                continue;
            }

            AccountsWithPasswordHashes++;

            bool isPepperProtected =
                passwordHash.StartsWith(
                    PepperPrefix,
                    StringComparison.Ordinal);

            string storedHash = isPepperProtected
                ? passwordHash[PepperPrefix.Length..]
                : passwordHash;

            if (!HasIdentityV3Salt(storedHash))
            {
                UnrecognizedHashes++;
                continue;
            }

            SaltProtectedAccounts++;

            if (isPepperProtected)
            {
                PepperProtectedAccounts++;
            }
            else
            {
                LegacyAccounts++;
            }
        }
    }

    private bool IsPepperConfigured()
    {
        string? pepper =
            _configuration["PasswordSecurity:Pepper"];

        if (string.IsNullOrWhiteSpace(pepper))
        {
            return false;
        }

        try
        {
            return Convert.FromBase64String(pepper).Length >= 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool HasIdentityV3Salt(string storedHash)
    {
        try
        {
            byte[] hashBytes = Convert.FromBase64String(storedHash);

            // Identity V3 format marker.
            if (hashBytes.Length < 13 || hashBytes[0] != 0x01)
            {
                return false;
            }

            // Four bytes of PRF, four bytes of iterations,
            // followed by four bytes describing salt length.
            int saltLength = ReadInt32BigEndian(hashBytes, 9);

            // Require a non-empty salt and a non-empty derived subkey.
            return saltLength > 0 &&
                   hashBytes.Length > 13 + saltLength;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static int ReadInt32BigEndian(byte[] bytes, int offset)
    {
        return
            (bytes[offset] << 24) |
            (bytes[offset + 1] << 16) |
            (bytes[offset + 2] << 8) |
            bytes[offset + 3];
    }
}
