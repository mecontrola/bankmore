using BankMore.Services.CurrentAccount.Infrastructure.Services;
using FluentAssertions;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for Argon2PasswordHashService.
/// Tests verify password hashing and verification functionality.
/// </summary>
public class Argon2PasswordHashServiceTests
{
    private readonly Argon2PasswordHashService _service;

    public Argon2PasswordHashServiceTests()
    {
        _service = new Argon2PasswordHashService();
    }

    [Fact]
    public void HashPassword_WithValidPassword_ShouldReturnBase64String()
    {
        // Arrange
        var password = "SecurePassword123!";

        // Act
        var hash = _service.HashPassword(password);

        // Assert
        hash.Should().NotBeNullOrEmpty();
        // Verify it's valid Base64
        var action = () => Convert.FromBase64String(hash);
        action.Should().NotThrow();
    }

    [Fact]
    public void HashPassword_WithSamePassword_ShouldReturnDifferentHashes()
    {
        // Arrange
        var password = "SecurePassword123!";

        // Act
        var hash1 = _service.HashPassword(password);
        var hash2 = _service.HashPassword(password);

        // Assert
        hash1.Should().NotBe(hash2, "each hash should use a unique salt");
    }

    [Fact]
    public void HashPassword_WithNullPassword_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => _service.HashPassword(null!);

        // Assert
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("password");
    }

    [Fact]
    public void HashPassword_WithEmptyPassword_ShouldThrowArgumentException()
    {
        // Arrange
        var password = "";

        // Act
        var action = () => _service.HashPassword(password);

        // Assert
        action.Should().Throw<ArgumentException>()
            .WithParameterName("password")
            .WithMessage("*cannot be empty*");
    }

    [Fact]
    public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue()
    {
        // Arrange
        var password = "SecurePassword123!";
        var hash = _service.HashPassword(password);

        // Act
        var result = _service.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_WithIncorrectPassword_ShouldReturnFalse()
    {
        // Arrange
        var password = "SecurePassword123!";
        var wrongPassword = "WrongPassword456!";
        var hash = _service.HashPassword(password);

        // Act
        var result = _service.VerifyPassword(wrongPassword, hash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithNullPassword_ShouldThrowArgumentNullException()
    {
        // Arrange
        var hash = _service.HashPassword("test");

        // Act
        var action = () => _service.VerifyPassword(null!, hash);

        // Assert
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("password");
    }

    [Fact]
    public void VerifyPassword_WithNullHash_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => _service.VerifyPassword("test", null!);

        // Assert
        action.Should().Throw<ArgumentNullException>()
            .WithParameterName("hashedPassword");
    }

    [Fact]
    public void VerifyPassword_WithInvalidBase64Hash_ShouldReturnFalse()
    {
        // Arrange
        var invalidHash = "not-valid-base64!!!";

        // Act
        var result = _service.VerifyPassword("test", invalidHash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithTruncatedHash_ShouldReturnFalse()
    {
        // Arrange
        var password = "SecurePassword123!";
        var hash = _service.HashPassword(password);
        var truncatedHash = hash.Substring(0, hash.Length / 2);

        // Act
        var result = _service.VerifyPassword(password, truncatedHash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithModifiedHash_ShouldReturnFalse()
    {
        // Arrange
        var password = "SecurePassword123!";
        var hash = _service.HashPassword(password);
        var bytes = Convert.FromBase64String(hash);
        bytes[bytes.Length / 2] ^= 0xFF; // Flip some bits
        var modifiedHash = Convert.ToBase64String(bytes);

        // Act
        var result = _service.VerifyPassword(password, modifiedHash);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("a")]
    [InlineData("password")]
    [InlineData("VeryLongPasswordWithSpecialCharacters!@#$%^&*()_+-=[]{}|;':\",./<>?")]
    [InlineData("Unicode: 日本語 中文 한국어 العربية")]
    public void HashPassword_WithVariousPasswords_ShouldVerifyCorrectly(string password)
    {
        // Act
        var hash = _service.HashPassword(password);
        var result = _service.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithDefaultParameters_ShouldCreateValidService()
    {
        // Act
        var service = new Argon2PasswordHashService();

        // Assert
        var hash = service.HashPassword("test");
        service.VerifyPassword("test", hash).Should().BeTrue();
    }

    [Fact]
    public void Constructor_WithCustomParameters_ShouldCreateValidService()
    {
        // Arrange & Act
        var service = new Argon2PasswordHashService(
            degreeOfParallelism: 4,
            memorySize: 32768,
            iterations: 2);

        // Assert
        var hash = service.HashPassword("test");
        service.VerifyPassword("test", hash).Should().BeTrue();
    }

    [Theory]
    [InlineData(0, 65536, 4)]
    [InlineData(-1, 65536, 4)]
    [InlineData(8, 0, 4)]
    [InlineData(8, -1, 4)]
    [InlineData(8, 65536, 0)]
    [InlineData(8, 65536, -1)]
    public void Constructor_WithInvalidParameters_ShouldThrowArgumentOutOfRangeException(
        int degreeOfParallelism, int memorySize, int iterations)
    {
        // Act
        var action = () => new Argon2PasswordHashService(degreeOfParallelism, memorySize, iterations);

        // Assert
        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void HashPassword_OutputLength_ShouldBeConsistent()
    {
        // Arrange
        var passwords = new[] { "short", "medium length password", "very long password with lots of characters" };

        // Act
        var hashes = passwords.Select(p => _service.HashPassword(p)).ToList();

        // Assert
        // All hashes should have the same length (salt + hash = 16 + 32 = 48 bytes = 64 Base64 chars)
        hashes.Should().AllSatisfy(h =>
        {
            var bytes = Convert.FromBase64String(h);
            bytes.Length.Should().Be(48, "hash should be 16 bytes salt + 32 bytes hash");
        });
    }

    [Fact]
    public void VerifyPassword_WithDifferentServiceInstances_ShouldWork()
    {
        // Arrange
        var service1 = new Argon2PasswordHashService();
        var service2 = new Argon2PasswordHashService();
        var password = "SecurePassword123!";

        // Act
        var hash = service1.HashPassword(password);
        var result = service2.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue("verification should work across service instances with same parameters");
    }

    [Fact]
    public void VerifyPassword_WithDifferentParameters_ShouldFail()
    {
        // Arrange
        var service1 = new Argon2PasswordHashService(degreeOfParallelism: 8, memorySize: 65536, iterations: 4);
        var service2 = new Argon2PasswordHashService(degreeOfParallelism: 4, memorySize: 32768, iterations: 2);
        var password = "SecurePassword123!";

        // Act
        var hash = service1.HashPassword(password);
        var result = service2.VerifyPassword(password, hash);

        // Assert
        result.Should().BeFalse("different parameters should produce different hashes");
    }

    [Fact]
    public void VerifyPassword_CaseSensitivity_ShouldDistinguishPasswords()
    {
        // Arrange
        var password = "Password123";
        var hash = _service.HashPassword(password);

        // Act & Assert
        _service.VerifyPassword("Password123", hash).Should().BeTrue();
        _service.VerifyPassword("password123", hash).Should().BeFalse();
        _service.VerifyPassword("PASSWORD123", hash).Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithEmptyPassword_ShouldReturnFalse()
    {
        // Arrange
        var hash = _service.HashPassword("validPassword");

        // Act
        var result = _service.VerifyPassword("", hash);

        // Assert
        result.Should().BeFalse();
    }
}
