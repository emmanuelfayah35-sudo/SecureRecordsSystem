
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Services;

public class PepperPasswordHasher : IPasswordHasher<ApplicationUser>
{
    private const string PepperHashPrefix = "P1:";

    private readonly PasswordHasher<ApplicationUser> _identityHasher;
    private readonly byte[] _pepper;

    public PepperPasswordHasher(IConfiguration configuration)
    {
        string? pepperValue =
            configuration["PasswordSecurity:Pepper"];

        if (string.IsNullOrWhiteSpace(pepperValue))
        {
            throw new InvalidOperationException(
                "Password pepper is not configured.");
        }

        try
        {
            _pepper = Convert.FromBase64String(pepperValue);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                "The configured password pepper is invalid.", ex);
        }

        if (_pepper.Length < 32)
        {
            throw new InvalidOperationException(
                "The password pepper must contain at least 32 bytes.");
        }

        _identityHasher = new PasswordHasher<ApplicationUser>();
    }

    public string HashPassword(
        ApplicationUser user,
        string password)
    {
        string pepperedPassword = ApplyPepper(password);

        string identityHash =
            _identityHasher.HashPassword(user, pepperedPassword);

        return PepperHashPrefix + identityHash;
    }

    public PasswordVerificationResult VerifyHashedPassword(
        ApplicationUser user,
        string hashedPassword,
        string providedPassword)
    {
        if (hashedPassword.StartsWith(
                PepperHashPrefix,
                StringComparison.Ordinal))
        {
            string storedHash =
                hashedPassword[ PepperHashPrefix.Length.. ];

            string pepperedPassword = ApplyPepper(providedPassword);

            return _identityHasher.VerifyHashedPassword(
                user,
                storedHash,
                pepperedPassword);
        }

        // Support existing passwords created before pepper was introduced.
        var legacyResult = _identityHasher.VerifyHashedPassword(
            user,
            hashedPassword,
            providedPassword);

        if (legacyResult == PasswordVerificationResult.Failed)
        {
            return PasswordVerificationResult.Failed;
        }

        // Ask ASP.NET Identity to replace the old hash with a peppered hash.
        return PasswordVerificationResult.SuccessRehashNeeded;
    }

    private string ApplyPepper(string password)
    {
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        byte[] pepperedBytes =
            HMACSHA256.HashData(_pepper, passwordBytes);

        return Convert.ToBase64String(pepperedBytes);
    }
}
