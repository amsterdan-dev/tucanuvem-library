using System.Security.Cryptography;
using CompanyName.MyMeetings.BuildingBlocks.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;

public sealed class MeetingPasswordHasher : IPasswordHashing
{
    private readonly object _context = new();
    private readonly PasswordHasher<object> _identity = new(
        Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));

    public string Hash(string password) => _identity.HashPassword(_context, password);

    internal PasswordVerificationResult Verify(string storedHash, string password)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(storedHash);
        }
        catch (FormatException)
        {
            return PasswordVerificationResult.Failed;
        }

        // Existing MyMeetings rows use a marker byte, 16-byte salt and 32-byte SHA256-derived key.
        if (bytes.Length == 49 && bytes[0] == 0)
        {
            var derived = Rfc2898DeriveBytes.Pbkdf2(password, bytes.AsSpan(1, 16), 1000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(derived, bytes.AsSpan(17))
                ? PasswordVerificationResult.SuccessRehashNeeded
                : PasswordVerificationResult.Failed;
        }

        return _identity.VerifyHashedPassword(_context, storedHash, password);
    }
}

internal sealed class IdentityAccountPasswordHasher(MeetingPasswordHasher hasher) : IPasswordHasher<IdentityAccount>
{
    public string HashPassword(IdentityAccount user, string password) => hasher.Hash(password);

    public PasswordVerificationResult VerifyHashedPassword(IdentityAccount user, string hashedPassword, string providedPassword) =>
        hasher.Verify(hashedPassword, providedPassword);
}
