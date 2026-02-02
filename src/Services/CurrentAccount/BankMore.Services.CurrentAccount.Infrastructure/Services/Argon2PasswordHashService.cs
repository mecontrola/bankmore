using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Password hashing service using Argon2id algorithm.
/// Argon2id is a hybrid of Argon2i and Argon2d, providing resistance against
/// both side-channel attacks and GPU-based attacks.
/// </summary>
/// <remarks>
/// Requirements: 3.3 - Store passwords hashed with Argon2id algorithm
/// Requirements: 5.6 - Verify passwords using constant-time comparison to prevent timing attacks
/// </remarks>
public class Argon2PasswordHashService : IPasswordHashService
{
    /// <summary>
    /// Number of parallel threads to use for hashing.
    /// Higher values increase memory bandwidth requirements.
    /// </summary>
    private readonly int _degreeOfParallelism;

    /// <summary>
    /// Memory size in KB to use for hashing.
    /// Higher values increase resistance to GPU attacks.
    /// </summary>
    private readonly int _memorySize;

    /// <summary>
    /// Number of iterations (time cost).
    /// Higher values increase computation time.
    /// </summary>
    private readonly int _iterations;

    /// <summary>
    /// Length of the generated hash in bytes.
    /// </summary>
    private const int HashLength = 32;

    /// <summary>
    /// Length of the salt in bytes.
    /// </summary>
    private const int SaltLength = 16;

    /// <summary>
    /// Initializes a new instance of the Argon2PasswordHashService with default parameters.
    /// Default: DegreeOfParallelism=8, MemorySize=65536 (64MB), Iterations=4
    /// </summary>
    public Argon2PasswordHashService()
        : this(degreeOfParallelism: 8, memorySize: 65536, iterations: 4)
    {
    }

    /// <summary>
    /// Initializes a new instance of the Argon2PasswordHashService with configurable parameters.
    /// </summary>
    /// <param name="degreeOfParallelism">Number of parallel threads (default: 8)</param>
    /// <param name="memorySize">Memory size in KB (default: 65536 = 64MB)</param>
    /// <param name="iterations">Number of iterations (default: 4)</param>
    public Argon2PasswordHashService(int degreeOfParallelism, int memorySize, int iterations)
    {
        if (degreeOfParallelism <= 0)
            throw new ArgumentOutOfRangeException(nameof(degreeOfParallelism), "Degree of parallelism must be positive.");
        if (memorySize <= 0)
            throw new ArgumentOutOfRangeException(nameof(memorySize), "Memory size must be positive.");
        if (iterations <= 0)
            throw new ArgumentOutOfRangeException(nameof(iterations), "Iterations must be positive.");

        _degreeOfParallelism = degreeOfParallelism;
        _memorySize = memorySize;
        _iterations = iterations;
    }

    /// <inheritdoc />
    public string HashPassword(string password)
    {
        if (password is null)
            throw new ArgumentNullException(nameof(password));

        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be empty.", nameof(password));

        // Generate a cryptographically secure random salt
        var salt = RandomNumberGenerator.GetBytes(SaltLength);

        // Create Argon2id hasher with the password
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            DegreeOfParallelism = _degreeOfParallelism,
            MemorySize = _memorySize,
            Iterations = _iterations,
            Salt = salt
        };

        // Generate the hash
        var hash = argon2.GetBytes(HashLength);

        // Combine salt and hash into a single byte array
        // Format: [salt (16 bytes)][hash (32 bytes)]
        var combined = new byte[SaltLength + HashLength];
        Buffer.BlockCopy(salt, 0, combined, 0, SaltLength);
        Buffer.BlockCopy(hash, 0, combined, SaltLength, HashLength);

        // Return as Base64 string for storage
        return Convert.ToBase64String(combined);
    }

    /// <inheritdoc />
    public bool VerifyPassword(string password, string hashedPassword)
    {
        if (password is null)
            throw new ArgumentNullException(nameof(password));
        if (hashedPassword is null)
            throw new ArgumentNullException(nameof(hashedPassword));

        if (string.IsNullOrEmpty(password))
            return false;

        byte[] combined;
        try
        {
            combined = Convert.FromBase64String(hashedPassword);
        }
        catch (FormatException)
        {
            // Invalid Base64 string - password cannot match
            return false;
        }

        // Verify the combined array has the expected length
        if (combined.Length != SaltLength + HashLength)
            return false;

        // Extract the salt from the stored hash
        var salt = new byte[SaltLength];
        Buffer.BlockCopy(combined, 0, salt, 0, SaltLength);

        // Extract the stored hash
        var storedHash = new byte[HashLength];
        Buffer.BlockCopy(combined, SaltLength, storedHash, 0, HashLength);

        // Compute the hash of the provided password using the same salt
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            DegreeOfParallelism = _degreeOfParallelism,
            MemorySize = _memorySize,
            Iterations = _iterations,
            Salt = salt
        };

        var computedHash = argon2.GetBytes(HashLength);

        // Use constant-time comparison to prevent timing attacks
        // CryptographicOperations.FixedTimeEquals ensures the comparison takes
        // the same amount of time regardless of where the first difference occurs
        return CryptographicOperations.FixedTimeEquals(computedHash, storedHash);
    }
}
