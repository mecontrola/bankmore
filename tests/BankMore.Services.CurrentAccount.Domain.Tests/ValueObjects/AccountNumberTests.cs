using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.Domain.Tests.ValueObjects;

/// <summary>
/// Unit tests for the AccountNumber value object.
/// Tests format validation, generation, and equality functionality.
/// </summary>
public class AccountNumberTests
{
    #region Valid Account Number Tests

    [Theory]
    [InlineData("1234-56789")]
    [InlineData("0001-00001")]
    [InlineData("9999-99999")]
    [InlineData("0000-00000")]
    [InlineData("5678-12345")]
    public void Create_WithValidFormat_ShouldReturnAccountNumber(string accountNumber)
    {
        // Act
        var result = AccountNumber.Create(accountNumber);

        // Assert
        result.Should().NotBeNull();
        result.Value.Should().Be(accountNumber);
    }

    [Fact]
    public void Create_WithValidFormat_ShouldStoreExactValue()
    {
        // Arrange
        var accountNumber = "1234-56789";

        // Act
        var result = AccountNumber.Create(accountNumber);

        // Assert
        result.Value.Should().Be("1234-56789");
    }

    #endregion

    #region Invalid Account Number Tests

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrNullAccountNumber_ShouldThrowDomainException(string? accountNumber)
    {
        // Act
        var act = () => AccountNumber.Create(accountNumber!);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Account number cannot be empty")
            .Where(e => e.ErrorType == "INVALID_ACCOUNT");
    }

    [Theory]
    [InlineData("123-56789")]    // First part too short (3 digits)
    [InlineData("12345-56789")]  // First part too long (5 digits)
    [InlineData("1234-5678")]    // Second part too short (4 digits)
    [InlineData("1234-567890")]  // Second part too long (6 digits)
    [InlineData("123456789")]    // Missing hyphen
    [InlineData("1234567890")]   // Missing hyphen, 10 digits
    [InlineData("12345-6789")]   // Wrong split (5-4 instead of 4-5)
    public void Create_WithWrongFormat_ShouldThrowDomainException(string accountNumber)
    {
        // Act
        var act = () => AccountNumber.Create(accountNumber);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Account number must be in format XXXX-XXXXX")
            .Where(e => e.ErrorType == "INVALID_ACCOUNT");
    }

    [Theory]
    [InlineData("ABCD-12345")]   // Letters in first part
    [InlineData("1234-ABCDE")]   // Letters in second part
    [InlineData("12A4-56789")]   // Letter mixed in first part
    [InlineData("1234-567B9")]   // Letter mixed in second part
    [InlineData("1234_56789")]   // Underscore instead of hyphen
    [InlineData("1234 56789")]   // Space instead of hyphen
    [InlineData("1234--56789")]  // Double hyphen
    public void Create_WithInvalidCharacters_ShouldThrowDomainException(string accountNumber)
    {
        // Act
        var act = () => AccountNumber.Create(accountNumber);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Account number must be in format XXXX-XXXXX")
            .Where(e => e.ErrorType == "INVALID_ACCOUNT");
    }

    [Theory]
    [InlineData(" 1234-56789")]   // Leading space
    [InlineData("1234-56789 ")]   // Trailing space
    [InlineData(" 1234-56789 ")]  // Both leading and trailing spaces
    [InlineData("1234 -56789")]   // Space before hyphen
    [InlineData("1234- 56789")]   // Space after hyphen
    public void Create_WithWhitespaceInValue_ShouldThrowDomainException(string accountNumber)
    {
        // Act
        var act = () => AccountNumber.Create(accountNumber);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Account number must be in format XXXX-XXXXX")
            .Where(e => e.ErrorType == "INVALID_ACCOUNT");
    }

    #endregion

    #region Generate Tests

    [Fact]
    public void Generate_ShouldReturnValidAccountNumber()
    {
        // Act
        var accountNumber = AccountNumber.Generate();

        // Assert
        accountNumber.Should().NotBeNull();
        accountNumber.Value.Should().MatchRegex(@"^\d{4}-\d{5}$");
    }

    [Fact]
    public void Generate_ShouldReturnAccountNumberWithCorrectFormat()
    {
        // Act
        var accountNumber = AccountNumber.Generate();

        // Assert
        var parts = accountNumber.Value.Split('-');
        parts.Should().HaveCount(2);
        parts[0].Should().HaveLength(4);
        parts[1].Should().HaveLength(5);
    }

    [Fact]
    public void Generate_ShouldProduceValidFirstPart()
    {
        // Act
        var accountNumber = AccountNumber.Generate();

        // Assert
        var parts = accountNumber.Value.Split('-');
        var firstPart = int.Parse(parts[0]);
        firstPart.Should().BeInRange(1, 9999);
    }

    [Fact]
    public void Generate_ShouldProduceValidSecondPart()
    {
        // Act
        var accountNumber = AccountNumber.Generate();

        // Assert
        var parts = accountNumber.Value.Split('-');
        var secondPart = int.Parse(parts[1]);
        secondPart.Should().BeInRange(1, 99999);
    }

    [Fact]
    public void Generate_MultipleCalls_ShouldProduceDifferentValues()
    {
        // Act - Generate multiple account numbers
        var accountNumbers = Enumerable.Range(0, 100)
            .Select(_ => AccountNumber.Generate().Value)
            .ToList();

        // Assert - Should have some variety (not all the same)
        // Note: There's a tiny chance this could fail due to randomness,
        // but with 100 generations it's extremely unlikely
        accountNumbers.Distinct().Count().Should().BeGreaterThan(1);
    }

    [Fact]
    public void Generate_ShouldReturnAccountNumberThatPassesValidation()
    {
        // Act
        var generated = AccountNumber.Generate();

        // Assert - The generated value should be valid when passed to Create
        var act = () => AccountNumber.Create(generated.Value);
        act.Should().NotThrow();
    }

    #endregion

    #region Equality Tests

    [Fact]
    public void Equals_WithSameAccountNumber_ShouldReturnTrue()
    {
        // Arrange
        var accountNumber1 = AccountNumber.Create("1234-56789");
        var accountNumber2 = AccountNumber.Create("1234-56789");

        // Act & Assert
        accountNumber1.Should().Be(accountNumber2);
        (accountNumber1 == accountNumber2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentAccountNumber_ShouldReturnFalse()
    {
        // Arrange
        var accountNumber1 = AccountNumber.Create("1234-56789");
        var accountNumber2 = AccountNumber.Create("9876-54321");

        // Act & Assert
        accountNumber1.Should().NotBe(accountNumber2);
        (accountNumber1 != accountNumber2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithNull_ShouldReturnFalse()
    {
        // Arrange
        var accountNumber = AccountNumber.Create("1234-56789");

        // Act & Assert
        accountNumber.Equals(null).Should().BeFalse();
    }

    [Fact]
    public void GetHashCode_WithSameAccountNumber_ShouldReturnSameHashCode()
    {
        // Arrange
        var accountNumber1 = AccountNumber.Create("1234-56789");
        var accountNumber2 = AccountNumber.Create("1234-56789");

        // Act & Assert
        accountNumber1.GetHashCode().Should().Be(accountNumber2.GetHashCode());
    }

    [Fact]
    public void GetHashCode_WithDifferentAccountNumber_ShouldReturnDifferentHashCode()
    {
        // Arrange
        var accountNumber1 = AccountNumber.Create("1234-56789");
        var accountNumber2 = AccountNumber.Create("9876-54321");

        // Act & Assert
        accountNumber1.GetHashCode().Should().NotBe(accountNumber2.GetHashCode());
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_ShouldReturnValue()
    {
        // Arrange
        var accountNumber = AccountNumber.Create("1234-56789");

        // Act
        var result = accountNumber.ToString();

        // Assert
        result.Should().Be("1234-56789");
    }

    [Fact]
    public void ToString_ForGeneratedAccountNumber_ShouldReturnValue()
    {
        // Arrange
        var accountNumber = AccountNumber.Generate();

        // Act
        var result = accountNumber.ToString();

        // Assert
        result.Should().Be(accountNumber.Value);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Create_WithMinimumValidValues_ShouldSucceed()
    {
        // Arrange - Minimum valid values (all zeros)
        var accountNumber = "0000-00000";

        // Act
        var result = AccountNumber.Create(accountNumber);

        // Assert
        result.Value.Should().Be("0000-00000");
    }

    [Fact]
    public void Create_WithMaximumValidValues_ShouldSucceed()
    {
        // Arrange - Maximum valid values (all nines)
        var accountNumber = "9999-99999";

        // Act
        var result = AccountNumber.Create(accountNumber);

        // Assert
        result.Value.Should().Be("9999-99999");
    }

    [Fact]
    public void Create_WithLeadingZeros_ShouldPreserveZeros()
    {
        // Arrange
        var accountNumber = "0001-00001";

        // Act
        var result = AccountNumber.Create(accountNumber);

        // Assert
        result.Value.Should().Be("0001-00001");
    }

    #endregion
}
