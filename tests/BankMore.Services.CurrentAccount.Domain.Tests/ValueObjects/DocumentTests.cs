using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.Domain.Tests.ValueObjects;

/// <summary>
/// Unit tests for the Document value object.
/// Tests CPF validation, creation, anonymization, and masking functionality.
/// </summary>
public class DocumentTests
{
    #region Valid CPF Tests

    [Theory]
    [InlineData("12345678909")] // Valid CPF without formatting
    [InlineData("123.456.789-09")] // Valid CPF with formatting
    [InlineData("  123.456.789-09  ")] // Valid CPF with whitespace
    [InlineData("52998224725")] // Another valid CPF
    [InlineData("11144477735")] // Another valid CPF
    public void Create_WithValidCpf_ShouldReturnDocument(string cpf)
    {
        // Act
        var document = Document.Create(cpf);

        // Assert
        document.Should().NotBeNull();
        document.Value.Should().HaveLength(11);
        document.Value.Should().MatchRegex(@"^\d{11}$");
    }

    [Fact]
    public void Create_WithValidCpf_ShouldStoreOnlyDigits()
    {
        // Arrange
        var cpfWithFormatting = "123.456.789-09";

        // Act
        var document = Document.Create(cpfWithFormatting);

        // Assert
        document.Value.Should().Be("12345678909");
    }

    #endregion

    #region Invalid CPF Tests

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrNullCpf_ShouldThrowDomainException(string? cpf)
    {
        // Act
        var act = () => Document.Create(cpf!);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Document cannot be empty")
            .Where(e => e.ErrorType == "INVALID_DOCUMENT");
    }

    [Theory]
    [InlineData("1234567890")] // 10 digits
    [InlineData("123456789012")] // 12 digits
    [InlineData("123")] // Too short
    [InlineData("12345")] // Too short
    public void Create_WithWrongNumberOfDigits_ShouldThrowDomainException(string cpf)
    {
        // Act
        var act = () => Document.Create(cpf);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Document must have 11 digits")
            .Where(e => e.ErrorType == "INVALID_DOCUMENT");
    }

    [Theory]
    [InlineData("00000000000")] // All zeros
    [InlineData("11111111111")] // All ones
    [InlineData("22222222222")] // All twos
    [InlineData("33333333333")] // All threes
    [InlineData("44444444444")] // All fours
    [InlineData("55555555555")] // All fives
    [InlineData("66666666666")] // All sixes
    [InlineData("77777777777")] // All sevens
    [InlineData("88888888888")] // All eights
    [InlineData("99999999999")] // All nines
    public void Create_WithAllSameDigits_ShouldThrowDomainException(string cpf)
    {
        // Act
        var act = () => Document.Create(cpf);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Invalid CPF")
            .Where(e => e.ErrorType == "INVALID_DOCUMENT");
    }

    [Theory]
    [InlineData("12345678900")] // Invalid check digit (correct is 09)
    [InlineData("12345678901")] // Invalid check digit
    [InlineData("11111111112")] // Invalid (almost all same)
    [InlineData("12345678910")] // Invalid check digits
    public void Create_WithInvalidCheckDigits_ShouldThrowDomainException(string cpf)
    {
        // Act
        var act = () => Document.Create(cpf);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("Invalid CPF")
            .Where(e => e.ErrorType == "INVALID_DOCUMENT");
    }

    #endregion

    #region CreateAnonymized Tests

    [Fact]
    public void CreateAnonymized_ShouldReturnDocumentWithAllZeros()
    {
        // Act
        var document = Document.CreateAnonymized();

        // Assert
        document.Should().NotBeNull();
        document.Value.Should().Be("00000000000");
    }

    [Fact]
    public void CreateAnonymized_ShouldReturnConsistentValue()
    {
        // Act
        var document1 = Document.CreateAnonymized();
        var document2 = Document.CreateAnonymized();

        // Assert
        document1.Value.Should().Be(document2.Value);
    }

    #endregion

    #region CreatePseudonymized Tests

    [Fact]
    public void CreatePseudonymized_ShouldReturn11DigitDocument()
    {
        // Arrange
        var originalValue = "12345678909";

        // Act
        var document = Document.CreatePseudonymized(originalValue);

        // Assert
        document.Should().NotBeNull();
        document.Value.Should().HaveLength(11);
        document.Value.Should().MatchRegex(@"^\d{11}$");
    }

    [Fact]
    public void CreatePseudonymized_ShouldNotReturnOriginalValue()
    {
        // Arrange
        var originalValue = "12345678909";

        // Act
        var document = Document.CreatePseudonymized(originalValue);

        // Assert
        document.Value.Should().NotBe(originalValue);
    }

    [Fact]
    public void CreatePseudonymized_SameInput_ShouldReturnSameOutput()
    {
        // Arrange
        var originalValue = "12345678909";

        // Act
        var document1 = Document.CreatePseudonymized(originalValue);
        var document2 = Document.CreatePseudonymized(originalValue);

        // Assert - SHA-256 is deterministic
        document1.Value.Should().Be(document2.Value);
    }

    [Fact]
    public void CreatePseudonymized_DifferentInputs_ShouldReturnDifferentOutputs()
    {
        // Arrange
        var originalValue1 = "12345678909";
        var originalValue2 = "98765432100";

        // Act
        var document1 = Document.CreatePseudonymized(originalValue1);
        var document2 = Document.CreatePseudonymized(originalValue2);

        // Assert
        document1.Value.Should().NotBe(document2.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreatePseudonymized_WithEmptyOrNullInput_ShouldReturnAllZeros(string? input)
    {
        // Act
        var document = Document.CreatePseudonymized(input!);

        // Assert
        document.Value.Should().Be("00000000000");
    }

    [Fact]
    public void CreatePseudonymized_ShouldNotReturnAllZeros_ForValidInput()
    {
        // Arrange
        var originalValue = "12345678909";

        // Act
        var document = Document.CreatePseudonymized(originalValue);

        // Assert
        document.Value.Should().NotBe("00000000000");
    }

    [Fact]
    public void CreatePseudonymized_ShouldBeIrreversible()
    {
        // Arrange
        var originalValue = "12345678909";

        // Act
        var pseudonymized = Document.CreatePseudonymized(originalValue);

        // Assert - The pseudonymized value should not contain any recognizable part of the original
        // (This is a basic check; true irreversibility is guaranteed by SHA-256)
        pseudonymized.Value.Should().NotContain(originalValue[..3]);
        pseudonymized.Value.Should().NotContain(originalValue[^3..]);
    }

    #endregion

    #region ToMasked Tests

    [Theory]
    [InlineData("12345678909", "123***09")]
    [InlineData("52998224725", "529***25")]
    [InlineData("11144477735", "111***35")]
    public void ToMasked_ShouldReturnCorrectFormat(string cpf, string expectedMasked)
    {
        // Arrange
        var document = Document.Create(cpf);

        // Act
        var masked = document.ToMasked();

        // Assert
        masked.Should().Be(expectedMasked);
    }

    [Fact]
    public void ToMasked_ShouldShowFirst3AndLast2Digits()
    {
        // Arrange
        var document = Document.Create("12345678909");

        // Act
        var masked = document.ToMasked();

        // Assert
        masked.Should().StartWith("123");
        masked.Should().EndWith("09");
        masked.Should().Contain("***");
        masked.Should().HaveLength(8); // 3 + 3 + 2
    }

    [Fact]
    public void ToMasked_ForAnonymizedDocument_ShouldReturnMaskedZeros()
    {
        // Arrange
        var document = Document.CreateAnonymized();

        // Act
        var masked = document.ToMasked();

        // Assert
        masked.Should().Be("000***00");
    }

    #endregion

    #region Equality Tests

    [Fact]
    public void Equals_WithSameCpf_ShouldReturnTrue()
    {
        // Arrange
        var document1 = Document.Create("12345678909");
        var document2 = Document.Create("123.456.789-09");

        // Act & Assert
        document1.Should().Be(document2);
        (document1 == document2).Should().BeTrue();
    }

    [Fact]
    public void Equals_WithDifferentCpf_ShouldReturnFalse()
    {
        // Arrange
        var document1 = Document.Create("12345678909");
        var document2 = Document.Create("52998224725");

        // Act & Assert
        document1.Should().NotBe(document2);
        (document1 != document2).Should().BeTrue();
    }

    [Fact]
    public void GetHashCode_WithSameCpf_ShouldReturnSameHashCode()
    {
        // Arrange
        var document1 = Document.Create("12345678909");
        var document2 = Document.Create("123.456.789-09");

        // Act & Assert
        document1.GetHashCode().Should().Be(document2.GetHashCode());
    }

    #endregion

    #region ToString Tests

    [Fact]
    public void ToString_ShouldReturnRawValue()
    {
        // Arrange
        var document = Document.Create("123.456.789-09");

        // Act
        var result = document.ToString();

        // Assert
        result.Should().Be("12345678909");
    }

    #endregion

    #region CPF Validation Algorithm Tests

    /// <summary>
    /// Tests the CPF validation algorithm with known valid CPFs.
    /// These CPFs have been verified to pass the Brazilian standard algorithm.
    /// </summary>
    [Theory]
    [InlineData("12345678909")] // First check digit: 0, Second check digit: 9
    [InlineData("52998224725")] // Known valid CPF
    [InlineData("11144477735")] // Known valid CPF
    public void Create_WithKnownValidCpfs_ShouldSucceed(string cpf)
    {
        // Act
        var act = () => Document.Create(cpf);

        // Assert
        act.Should().NotThrow();
    }

    /// <summary>
    /// Verifies the first check digit calculation.
    /// For CPF 123456789XX:
    /// Sum = 1*10 + 2*9 + 3*8 + 4*7 + 5*6 + 6*5 + 7*4 + 8*3 + 9*2 = 210
    /// Remainder = 210 % 11 = 1
    /// Check digit = 11 - 1 = 10, but since >= 10, it becomes 0
    /// </summary>
    [Fact]
    public void Create_ShouldValidateFirstCheckDigitCorrectly()
    {
        // CPF with correct first check digit (0) but wrong second
        var act = () => Document.Create("12345678900");

        // Should fail because second check digit is wrong
        act.Should().Throw<DomainException>();
    }

    /// <summary>
    /// Verifies the second check digit calculation.
    /// For CPF 1234567890X:
    /// Sum = 1*11 + 2*10 + 3*9 + 4*8 + 5*7 + 6*6 + 7*5 + 8*4 + 9*3 + 0*2 = 255
    /// Remainder = 255 % 11 = 2
    /// Check digit = 11 - 2 = 9
    /// </summary>
    [Fact]
    public void Create_ShouldValidateSecondCheckDigitCorrectly()
    {
        // CPF 12345678909 should be valid (first digit 0, second digit 9)
        var document = Document.Create("12345678909");
        document.Value.Should().Be("12345678909");
    }

    #endregion
}
