using BankMore.Services.CurrentAccount.Infrastructure.Services;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
/// **Validates: Requirements 3.3**
/// 
/// Property 10: Password Hashing Round-Trip
/// *For any* password string, hashing with Argon2PasswordHashService.HashPassword() and then 
/// verifying with VerifyPassword() using the same password should return true. 
/// Verifying with a different password should return false.
/// </summary>
public class Argon2PasswordHashServicePropertyTests
{
    /// <summary>
    /// Service instance with reduced parameters for faster test execution.
    /// Using lower memory and iteration counts to speed up property tests
    /// while still validating the core algorithm behavior.
    /// </summary>
    private readonly Argon2PasswordHashService _service;

    public Argon2PasswordHashServicePropertyTests()
    {
        // Use reduced parameters for faster property test execution
        // The algorithm correctness is independent of these parameters
        _service = new Argon2PasswordHashService(
            degreeOfParallelism: 2,
            memorySize: 8192,  // 8MB instead of 64MB
            iterations: 1);
    }

    #region Helper Methods

    /// <summary>
    /// Generates a non-empty password string from byte values.
    /// </summary>
    private static string GeneratePasswordFromBytes(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
            return "a"; // Minimum valid password

        // Convert bytes to printable ASCII characters (33-126)
        var chars = bytes.Select(b => (char)(33 + (b % 94))).ToArray();
        return new string(chars);
    }

    /// <summary>
    /// Generates a password with specific length from seed bytes.
    /// </summary>
    private static string GeneratePasswordWithLength(byte seed, int length)
    {
        var chars = new char[length];
        for (int i = 0; i < length; i++)
        {
            chars[i] = (char)(33 + ((seed + i) % 94));
        }
        return new string(chars);
    }

    #endregion

    #region Property Tests - Round-Trip Verification

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any non-empty password, hashing and then verifying with the same password 
    /// should return true.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool PasswordHash_RoundTrip_ShouldVerifyCorrectly(NonEmptyString password)
    {
        var hash = _service.HashPassword(password.Get);
        return _service.VerifyPassword(password.Get, hash);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any two different passwords, hashing the first and verifying with the second
    /// should return false.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool PasswordHash_WithDifferentPassword_ShouldNotVerify(
        NonEmptyString password1, NonEmptyString password2)
    {
        // Skip if passwords happen to be the same
        if (password1.Get == password2.Get)
            return true;

        var hash = _service.HashPassword(password1.Get);
        return !_service.VerifyPassword(password2.Get, hash);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any non-empty password, hashing twice should produce different hashes
    /// (due to random salt), but both should verify correctly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_MultipleTimes_ShouldProduceDifferentHashesThatAllVerify(NonEmptyString password)
    {
        var hash1 = _service.HashPassword(password.Get);
        var hash2 = _service.HashPassword(password.Get);

        // Hashes should be different (different salts)
        var hashesAreDifferent = hash1 != hash2;

        // Both hashes should verify with the original password
        var hash1Verifies = _service.VerifyPassword(password.Get, hash1);
        var hash2Verifies = _service.VerifyPassword(password.Get, hash2);

        return hashesAreDifferent && hash1Verifies && hash2Verifies;
    }

    #endregion

    #region Property Tests - Hash Format

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any non-empty password, the hash should be a valid Base64 string
    /// with the expected length (salt + hash = 16 + 32 = 48 bytes).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool PasswordHash_ShouldProduceValidBase64WithCorrectLength(NonEmptyString password)
    {
        var hash = _service.HashPassword(password.Get);

        // Should be valid Base64
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(hash);
        }
        catch (FormatException)
        {
            return false;
        }

        // Should be exactly 48 bytes (16 salt + 32 hash)
        return bytes.Length == 48;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any non-empty password, the hash should not be empty or null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool PasswordHash_ShouldNeverBeNullOrEmpty(NonEmptyString password)
    {
        var hash = _service.HashPassword(password.Get);
        return !string.IsNullOrEmpty(hash);
    }

    #endregion

    #region Property Tests - Hash Integrity

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any non-empty password, modifying any byte in the hash should cause
    /// verification to fail (hash integrity).
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_WhenModified_ShouldFailVerification(NonEmptyString password, byte bytePosition)
    {
        var hash = _service.HashPassword(password.Get);
        var bytes = Convert.FromBase64String(hash);

        // Modify a byte at a position determined by the random byte
        var position = bytePosition % bytes.Length;
        bytes[position] ^= 0xFF; // Flip all bits

        var modifiedHash = Convert.ToBase64String(bytes);

        // Verification should fail with modified hash
        return !_service.VerifyPassword(password.Get, modifiedHash);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any non-empty password, truncating the hash should cause verification to fail.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_WhenTruncated_ShouldFailVerification(NonEmptyString password, PositiveInt truncateAmount)
    {
        var hash = _service.HashPassword(password.Get);

        // Truncate by at least 1 character, but not the entire string
        var truncateBy = (truncateAmount.Get % (hash.Length - 1)) + 1;
        var truncatedHash = hash.Substring(0, hash.Length - truncateBy);

        // Verification should fail with truncated hash
        return !_service.VerifyPassword(password.Get, truncatedHash);
    }

    #endregion

    #region Property Tests - Password Variations

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For passwords of various lengths (1-100 characters), hashing and verification should work correctly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_WithVariousLengths_ShouldRoundTripCorrectly(byte seed, PositiveInt lengthFactor)
    {
        // Generate passwords of different lengths (1-100)
        var length = (lengthFactor.Get % 100) + 1;
        var password = GeneratePasswordWithLength(seed, length);

        var hash = _service.HashPassword(password);
        return _service.VerifyPassword(password, hash);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For passwords with special characters, hashing and verification should work correctly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_WithSpecialCharacters_ShouldRoundTripCorrectly(byte index)
    {
        var specialPasswords = new[]
        {
            "!@#$%^&*()",
            "[]{}|;':\",./<>?",
            "\\`~",
            "password with spaces",
            "\t\n\r",
            "very!@#$%^&*()_+-=[]{}|;':\",./<>?long!@#$%^&*()password",
            "a\x01b", // control character
            "mixed123!@#ABC"
        };

        var password = specialPasswords[index % specialPasswords.Length];
        var hash = _service.HashPassword(password);
        return _service.VerifyPassword(password, hash);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For passwords with Unicode characters, hashing and verification should work correctly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_WithUnicodeCharacters_ShouldRoundTripCorrectly(byte index)
    {
        var unicodePasswords = new[]
        {
            "日本語パスワード",
            "中文密码",
            "한국어비밀번호",
            "العربية",
            "Пароль",
            "Κωδικός",
            "🔐🔑🔒",
            "Ñoño123",
            "Ümläüt",
            "Çédille"
        };

        var password = unicodePasswords[index % unicodePasswords.Length];
        var hash = _service.HashPassword(password);
        return _service.VerifyPassword(password, hash);
    }

    #endregion

    #region Property Tests - Case Sensitivity

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any password containing letters, changing the case should cause verification to fail.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_ShouldBeCaseSensitive(NonEmptyString password)
    {
        var originalPassword = password.Get;

        // Skip if password has no letters
        if (!originalPassword.Any(char.IsLetter))
            return true;

        var hash = _service.HashPassword(originalPassword);

        // Create a case-modified version
        var modifiedPassword = new string(originalPassword.Select(c =>
            char.IsLetter(c) ? (char.IsUpper(c) ? char.ToLower(c) : char.ToUpper(c)) : c
        ).ToArray());

        // If the password changed, verification should fail
        if (originalPassword != modifiedPassword)
        {
            return !_service.VerifyPassword(modifiedPassword, hash);
        }

        // If password didn't change (no letters that can be case-swapped), skip
        return true;
    }

    #endregion

    #region Property Tests - Service Instance Independence

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any password, a hash created by one service instance should be verifiable
    /// by another instance with the same parameters.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_ShouldBeVerifiableAcrossServiceInstances(NonEmptyString password)
    {
        var service1 = new Argon2PasswordHashService(
            degreeOfParallelism: 2,
            memorySize: 8192,
            iterations: 1);

        var service2 = new Argon2PasswordHashService(
            degreeOfParallelism: 2,
            memorySize: 8192,
            iterations: 1);

        var hash = service1.HashPassword(password.Get);
        return service2.VerifyPassword(password.Get, hash);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any password, a hash created with one set of parameters should NOT verify
    /// with a service using different parameters.
    /// </summary>
    [Property(MaxTest = 30)]
    public bool PasswordHash_WithDifferentParameters_ShouldNotVerify(NonEmptyString password)
    {
        var service1 = new Argon2PasswordHashService(
            degreeOfParallelism: 2,
            memorySize: 8192,
            iterations: 1);

        var service2 = new Argon2PasswordHashService(
            degreeOfParallelism: 4,
            memorySize: 16384,
            iterations: 2);

        var hash = service1.HashPassword(password.Get);
        return !service2.VerifyPassword(password.Get, hash);
    }

    #endregion

    #region Property Tests - Determinism

    /// <summary>
    /// Feature: bankmore-foundation, Property 10: Password Hashing Round-Trip
    /// **Validates: Requirements 3.3**
    /// 
    /// For any password, verification should be deterministic - 
    /// verifying the same password against the same hash should always return the same result.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool PasswordHash_VerificationShouldBeDeterministic(NonEmptyString password)
    {
        var hash = _service.HashPassword(password.Get);

        // Verify multiple times
        var result1 = _service.VerifyPassword(password.Get, hash);
        var result2 = _service.VerifyPassword(password.Get, hash);
        var result3 = _service.VerifyPassword(password.Get, hash);

        // All results should be true and identical
        return result1 && result2 && result3;
    }

    #endregion
}
