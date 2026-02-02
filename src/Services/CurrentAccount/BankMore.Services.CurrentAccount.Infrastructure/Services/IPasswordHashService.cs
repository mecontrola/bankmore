namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Interface for password hashing and verification operations.
/// Implementations should use secure hashing algorithms with salt generation
/// and constant-time comparison for verification.
/// </summary>
public interface IPasswordHashService
{
    /// <summary>
    /// Hashes a password using a secure algorithm with automatic salt generation.
    /// </summary>
    /// <param name="password">The plain text password to hash.</param>
    /// <returns>A Base64-encoded string containing the salt and hash combined.</returns>
    string HashPassword(string password);

    /// <summary>
    /// Verifies a password against a previously hashed password.
    /// Uses constant-time comparison to prevent timing attacks.
    /// </summary>
    /// <param name="password">The plain text password to verify.</param>
    /// <param name="hashedPassword">The previously hashed password to compare against.</param>
    /// <returns>True if the password matches; otherwise, false.</returns>
    bool VerifyPassword(string password, string hashedPassword);
}
