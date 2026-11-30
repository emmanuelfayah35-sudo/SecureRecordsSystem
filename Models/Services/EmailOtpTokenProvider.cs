
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using SecureRecordsSystem.Models;
using System.Globalization;
using System.Security.Cryptography;

namespace SecureRecordsSystem.Services;

public class EmailOtpTokenProvider : IUserTwoFactorTokenProvider<ApplicationUser>
{
    private readonly IMemoryCache _memoryCache;

    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);

    public EmailOtpTokenProvider(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache;
    }

    public Task<string> GenerateAsync(
        string purpose,
        UserManager<ApplicationUser> manager,
        ApplicationUser user)
    {
        string code = RandomNumberGenerator
            .GetInt32(0, 1_000_000)
            .ToString("D6", CultureInfo.InvariantCulture);

        string cacheKey = GetCacheKey(user.Id, purpose);

        byte[] codeHash = HashCode(user.Id, purpose, code);

        _memoryCache.Set(
            cacheKey,
            codeHash,
            new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CodeLifetime
            });

        return Task.FromResult(code);
    }

    public Task<bool> ValidateAsync(
        string purpose,
        string token,
        UserManager<ApplicationUser> manager,
        ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            token.Length != 6 ||
            token.Any(character => !char.IsDigit(character)))
        {
            return Task.FromResult(false);
        }

        string cacheKey = GetCacheKey(user.Id, purpose);

        if (!_memoryCache.TryGetValue(cacheKey, out byte[]? storedHash) ||
            storedHash == null)
        {
            return Task.FromResult(false);
        }

        byte[] suppliedHash = HashCode(user.Id, purpose, token);

        bool isValid = CryptographicOperations.FixedTimeEquals(
            storedHash,
            suppliedHash);

        if (isValid)
        {
            _memoryCache.Remove(cacheKey);
        }

        return Task.FromResult(isValid);
    }

    public Task<bool> CanGenerateTwoFactorTokenAsync(
        UserManager<ApplicationUser> manager,
        ApplicationUser user)
    {
        return Task.FromResult(
            user.EmailConfirmed &&
            !string.IsNullOrWhiteSpace(user.Email));
    }

    private static string GetCacheKey(string userId, string purpose)
    {
        return $"EmailOtp_{userId}_{purpose}";
    }

    private static byte[] HashCode(
        string userId,
        string purpose,
        string code)
    {
        string value = $"{userId}:{purpose}:{code}";

        return SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(value));
    }
}