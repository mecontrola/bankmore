using BankMore.Shared.Infrastructure.Logging;
using FluentAssertions;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Unit tests for the DataMasker utility class.
/// </summary>
/// <remarks>
/// Validates Requirement 2.5: WHEN logging sensitive data, THE System SHALL mask personal information.
/// </remarks>
public class DataMaskerTests
{
    #region MaskCpf Tests

    [Theory]
    [InlineData("12345678901", "123***01")]
    [InlineData("00000000000", "000***00")]
    [InlineData("99999999999", "999***99")]
    [InlineData("11122233344", "111***44")]
    public void MaskCpf_WithValidUnformattedCpf_ShouldReturnMaskedFormat(string cpf, string expected)
    {
        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("123.456.789-01", "123***01")]
    [InlineData("000.000.000-00", "000***00")]
    [InlineData("111.222.333-44", "111***44")]
    public void MaskCpf_WithFormattedCpf_ShouldReturnMaskedFormat(string cpf, string expected)
    {
        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MaskCpf_WithNull_ShouldReturnNull()
    {
        // Act
        var result = DataMasker.MaskCpf(null);

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MaskCpf_WithEmptyOrWhitespace_ShouldReturnEmptyString(string cpf)
    {
        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("1234567890")]      // 10 digits
    [InlineData("123456789012")]    // 12 digits
    [InlineData("abc")]             // Non-numeric
    [InlineData("12345")]           // Too short
    public void MaskCpf_WithInvalidCpf_ShouldReturnOriginalValue(string cpf)
    {
        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert
        result.Should().Be(cpf);
    }

    [Theory]
    [InlineData("123-456-789-01", "123***01")]  // Different separator
    [InlineData("123 456 789 01", "123***01")]  // Spaces
    [InlineData("(123)456789-01", "123***01")]  // Parentheses
    public void MaskCpf_WithVariousFormats_ShouldExtractDigitsAndMask(string cpf, string expected)
    {
        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert
        result.Should().Be(expected);
    }

    #endregion

    #region MaskEmail Tests

    [Theory]
    [InlineData("john.doe@example.com", "j***@example.com")]
    [InlineData("a@test.com", "a***@test.com")]
    [InlineData("user123@domain.org", "u***@domain.org")]
    [InlineData("test@subdomain.example.com", "t***@subdomain.example.com")]
    public void MaskEmail_WithValidEmail_ShouldReturnMaskedFormat(string email, string expected)
    {
        // Act
        var result = DataMasker.MaskEmail(email);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MaskEmail_WithNull_ShouldReturnNull()
    {
        // Act
        var result = DataMasker.MaskEmail(null);

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MaskEmail_WithEmptyOrWhitespace_ShouldReturnEmptyString(string email)
    {
        // Act
        var result = DataMasker.MaskEmail(email);

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("invalid")]           // No @ symbol
    [InlineData("@domain.com")]       // @ at start
    [InlineData("nodomain")]          // No domain
    public void MaskEmail_WithInvalidEmail_ShouldReturnOriginalValue(string email)
    {
        // Act
        var result = DataMasker.MaskEmail(email);

        // Assert
        result.Should().Be(email);
    }

    #endregion

    #region MaskPhone Tests

    [Theory]
    [InlineData("11987654321", "***-***-4321")]
    [InlineData("1234567890", "***-***-7890")]
    [InlineData("5551234", "***-***-1234")]
    public void MaskPhone_WithValidUnformattedPhone_ShouldReturnMaskedFormat(string phone, string expected)
    {
        // Act
        var result = DataMasker.MaskPhone(phone);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("+55 11 98765-4321", "***-***-4321")]
    [InlineData("(11) 98765-4321", "***-***-4321")]
    [InlineData("11-98765-4321", "***-***-4321")]
    [InlineData("(555) 123-4567", "***-***-4567")]
    public void MaskPhone_WithFormattedPhone_ShouldReturnMaskedFormat(string phone, string expected)
    {
        // Act
        var result = DataMasker.MaskPhone(phone);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MaskPhone_WithNull_ShouldReturnNull()
    {
        // Act
        var result = DataMasker.MaskPhone(null);

        // Assert
        result.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MaskPhone_WithEmptyOrWhitespace_ShouldReturnEmptyString(string phone)
    {
        // Act
        var result = DataMasker.MaskPhone(phone);

        // Assert
        result.Should().BeEmpty();
    }

    [Theory]
    [InlineData("123")]       // Less than 4 digits
    [InlineData("12")]        // Less than 4 digits
    [InlineData("abc")]       // Non-numeric
    public void MaskPhone_WithInvalidPhone_ShouldReturnOriginalValue(string phone)
    {
        // Act
        var result = DataMasker.MaskPhone(phone);

        // Assert
        result.Should().Be(phone);
    }

    [Fact]
    public void MaskPhone_WithExactlyFourDigits_ShouldReturnMaskedFormat()
    {
        // Arrange
        var phone = "1234";

        // Act
        var result = DataMasker.MaskPhone(phone);

        // Assert
        result.Should().Be("***-***-1234");
    }

    #endregion
}