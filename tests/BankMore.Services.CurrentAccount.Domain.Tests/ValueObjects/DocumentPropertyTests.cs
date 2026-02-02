using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;

namespace BankMore.Services.CurrentAccount.Domain.Tests.ValueObjects;

/// <summary>
/// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
/// **Validates: Requirements 3.1, 3.8**
/// 
/// Property 8: CPF Validation Algorithm
/// *For any* 11-digit string, the Document.Create() method should accept it if and only if 
/// it passes the Brazilian CPF checksum algorithm (both verification digits are correct) 
/// and the digits are not all identical.
/// </summary>
public class DocumentPropertyTests
{
    #region CPF Generation Helpers

    /// <summary>
    /// Calculates the first check digit of a CPF based on the first 9 digits.
    /// Formula: Sum = d[0]*10 + d[1]*9 + ... + d[8]*2
    /// remainder = sum % 11
    /// digit = remainder &lt; 2 ? 0 : 11 - remainder
    /// </summary>
    private static int CalculateFirstCheckDigit(int[] digits)
    {
        var sum = 0;
        for (int i = 0; i < 9; i++)
            sum += digits[i] * (10 - i);

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    /// <summary>
    /// Calculates the second check digit of a CPF based on the first 10 digits.
    /// Formula: Sum = d[0]*11 + d[1]*10 + ... + d[9]*2
    /// remainder = sum % 11
    /// digit = remainder &lt; 2 ? 0 : 11 - remainder
    /// </summary>
    private static int CalculateSecondCheckDigit(int[] digits)
    {
        var sum = 0;
        for (int i = 0; i < 10; i++)
            sum += digits[i] * (11 - i);

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    /// <summary>
    /// Generates a valid CPF string from 9 base digits by calculating the check digits.
    /// </summary>
    private static string GenerateValidCpf(int[] baseDigits)
    {
        var digits = new int[11];
        Array.Copy(baseDigits, digits, 9);

        digits[9] = CalculateFirstCheckDigit(digits);
        digits[10] = CalculateSecondCheckDigit(digits);

        return string.Concat(digits.Select(d => d.ToString()));
    }

    /// <summary>
    /// Generates 9 base digits from byte values, ensuring they are not all identical.
    /// </summary>
    private static int[] GenerateBaseDigits(byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var digits = new[]
        {
            d1 % 10,
            d2 % 10,
            d3 % 10,
            d4 % 10,
            d5 % 10,
            d6 % 10,
            d7 % 10,
            d8 % 10,
            d9 % 10
        };

        // Ensure not all digits are the same by modifying the last digit if needed
        if (digits.Distinct().Count() == 1)
        {
            digits[8] = (digits[8] + 1) % 10;
        }

        return digits;
    }

    /// <summary>
    /// Generates an invalid CPF by corrupting one of the check digits.
    /// </summary>
    private static string GenerateInvalidCpf(int[] baseDigits, bool corruptFirstDigit)
    {
        var digits = new int[11];
        Array.Copy(baseDigits, digits, 9);

        digits[9] = CalculateFirstCheckDigit(digits);
        digits[10] = CalculateSecondCheckDigit(digits);

        // Corrupt one of the check digits
        if (corruptFirstDigit)
        {
            digits[9] = (digits[9] + 1) % 10;
        }
        else
        {
            digits[10] = (digits[10] + 1) % 10;
        }

        return string.Concat(digits.Select(d => d.ToString()));
    }

    #endregion

    #region Property Tests - Valid CPF Acceptance

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any 9 base digits (not all identical), generating a CPF with correct check digits
    /// should be accepted by Document.Create().
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_WithCorrectCheckDigits_ShouldBeAccepted(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        // Generate base digits ensuring they're not all identical
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);

        // Generate valid CPF with correct check digits
        var validCpf = GenerateValidCpf(baseDigits);

        try
        {
            var document = Document.Create(validCpf);
            return document != null && document.Value == validCpf;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF, the stored value should contain only 11 digits (no formatting).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_StoredValue_ShouldContainOnly11Digits(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        var document = Document.Create(validCpf);

        return document.Value.Length == 11 &&
               document.Value.All(char.IsDigit);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF with formatting (dots and dashes), Document.Create() should
    /// accept it and store only the 11 digits.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_WithFormatting_ShouldBeAcceptedAndStoreOnlyDigits(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        // Format as XXX.XXX.XXX-XX
        var formattedCpf = $"{validCpf[..3]}.{validCpf[3..6]}.{validCpf[6..9]}-{validCpf[9..]}";

        var document = Document.Create(formattedCpf);

        return document.Value == validCpf;
    }

    #endregion

    #region Property Tests - Invalid CPF Rejection

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any CPF with an incorrect first check digit, Document.Create() should reject it.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InvalidCpf_WithWrongFirstCheckDigit_ShouldBeRejected(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var invalidCpf = GenerateInvalidCpf(baseDigits, corruptFirstDigit: true);

        try
        {
            Document.Create(invalidCpf);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_DOCUMENT";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any CPF with an incorrect second check digit, Document.Create() should reject it.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InvalidCpf_WithWrongSecondCheckDigit_ShouldBeRejected(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var invalidCpf = GenerateInvalidCpf(baseDigits, corruptFirstDigit: false);

        try
        {
            Document.Create(invalidCpf);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_DOCUMENT";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any CPF where all 11 digits are identical, Document.Create() should reject it.
    /// </summary>
    [Property(MaxTest = 10)]
    public bool InvalidCpf_WithAllIdenticalDigits_ShouldBeRejected(byte digit)
    {
        var d = digit % 10;
        var identicalCpf = new string((char)('0' + d), 11);

        try
        {
            Document.Create(identicalCpf);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INVALID_DOCUMENT";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any random 11-digit string that doesn't pass the checksum algorithm,
    /// Document.Create() should reject it.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool RandomInvalidCpf_ShouldBeRejected(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate a random 11-digit string
        var digits = new[]
        {
            d1 % 10,
            d2 % 10,
            d3 % 10,
            d4 % 10,
            d5 % 10,
            d6 % 10,
            d7 % 10,
            d8 % 10,
            d9 % 10,
            d10 % 10,
            d11 % 10
        };

        var cpf = string.Concat(digits.Select(d => d.ToString()));

        // Check if this happens to be a valid CPF
        var baseDigits = digits.Take(9).ToArray();
        var expectedFirstCheckDigit = CalculateFirstCheckDigit(baseDigits);

        if (digits[9] != expectedFirstCheckDigit)
        {
            // First check digit is wrong, should be rejected
            try
            {
                Document.Create(cpf);
                return false;
            }
            catch (DomainException)
            {
                return true;
            }
        }

        var digitsWithFirstCheck = digits.Take(10).ToArray();
        var expectedSecondCheckDigit = CalculateSecondCheckDigit(digitsWithFirstCheck);

        if (digits[10] != expectedSecondCheckDigit)
        {
            // Second check digit is wrong, should be rejected
            try
            {
                Document.Create(cpf);
                return false;
            }
            catch (DomainException)
            {
                return true;
            }
        }

        // Check if all digits are identical
        if (digits.Distinct().Count() == 1)
        {
            try
            {
                Document.Create(cpf);
                return false;
            }
            catch (DomainException)
            {
                return true;
            }
        }

        // This is actually a valid CPF, should be accepted
        try
        {
            var document = Document.Create(cpf);
            return document != null;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    #endregion

    #region Property Tests - Check Digit Algorithm Verification

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF, the first check digit should satisfy the formula:
    /// Sum = d[0]*10 + d[1]*9 + ... + d[8]*2, remainder = sum % 11, 
    /// digit = remainder &lt; 2 ? 0 : 11 - remainder
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_FirstCheckDigit_ShouldSatisfyAlgorithm(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        var document = Document.Create(validCpf);
        var storedDigits = document.Value.Select(c => int.Parse(c.ToString())).ToArray();

        // Verify first check digit using the algorithm
        var sum = 0;
        for (int i = 0; i < 9; i++)
            sum += storedDigits[i] * (10 - i);

        var remainder = sum % 11;
        var expectedFirstCheckDigit = remainder < 2 ? 0 : 11 - remainder;

        return storedDigits[9] == expectedFirstCheckDigit;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF, the second check digit should satisfy the formula:
    /// Sum = d[0]*11 + d[1]*10 + ... + d[9]*2, remainder = sum % 11,
    /// digit = remainder &lt; 2 ? 0 : 11 - remainder
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_SecondCheckDigit_ShouldSatisfyAlgorithm(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        var document = Document.Create(validCpf);
        var storedDigits = document.Value.Select(c => int.Parse(c.ToString())).ToArray();

        // Verify second check digit using the algorithm
        var sum = 0;
        for (int i = 0; i < 10; i++)
            sum += storedDigits[i] * (11 - i);

        var remainder = sum % 11;
        var expectedSecondCheckDigit = remainder < 2 ? 0 : 11 - remainder;

        return storedDigits[10] == expectedSecondCheckDigit;
    }

    #endregion

    #region Property Tests - Edge Cases

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF, creating a Document should be idempotent - 
    /// creating from the stored value should produce an equal Document.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_Creation_ShouldBeIdempotent(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        var document1 = Document.Create(validCpf);
        var document2 = Document.Create(document1.Value);

        return document1.Equals(document2) && document1.Value == document2.Value;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF with leading zeros, Document.Create() should preserve them.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool ValidCpf_WithLeadingZeros_ShouldPreserveLeadingZeros(
        byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        // Create base digits starting with zeros
        var baseDigits = new[]
        {
            0, 0, 0,
            d4 % 10,
            d5 % 10,
            d6 % 10,
            d7 % 10,
            d8 % 10,
            d9 % 10
        };

        // Ensure not all digits are the same
        if (baseDigits.Distinct().Count() == 1)
        {
            baseDigits[8] = (baseDigits[8] + 1) % 10;
        }

        var validCpf = GenerateValidCpf(baseDigits);

        var document = Document.Create(validCpf);

        return document.Value.Length == 11 && document.Value.StartsWith("000");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF, the check digits should be in the range 0-9.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidCpf_CheckDigits_ShouldBeInRange0To9(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        var document = Document.Create(validCpf);
        var firstCheckDigit = int.Parse(document.Value[9].ToString());
        var secondCheckDigit = int.Parse(document.Value[10].ToString());

        return firstCheckDigit >= 0 && firstCheckDigit <= 9 &&
               secondCheckDigit >= 0 && secondCheckDigit <= 9;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// For any valid CPF with whitespace around it, Document.Create() should trim and accept it.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool ValidCpf_WithWhitespace_ShouldBeTrimmedAndAccepted(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9,
        byte leadingSpaces, byte trailingSpaces)
    {
        var baseDigits = GenerateBaseDigits(d1, d2, d3, d4, d5, d6, d7, d8, d9);
        var validCpf = GenerateValidCpf(baseDigits);

        var leading = new string(' ', (leadingSpaces % 5) + 1);
        var trailing = new string(' ', (trailingSpaces % 5) + 1);
        var cpfWithWhitespace = $"{leading}{validCpf}{trailing}";

        var document = Document.Create(cpfWithWhitespace);

        return document.Value == validCpf;
    }

    #endregion

    #region Specific Algorithm Verification Tests

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// Verifies that the algorithm correctly handles the case where remainder &lt; 2
    /// (check digit should be 0).
    /// </summary>
    [Fact]
    public void ValidCpf_WhenRemainderLessThan2_CheckDigitShouldBeZero()
    {
        // CPF 12345678909 has first check digit 0 (remainder = 1 < 2)
        // Sum = 1*10 + 2*9 + 3*8 + 4*7 + 5*6 + 6*5 + 7*4 + 8*3 + 9*2 = 210
        // 210 % 11 = 1, which is < 2, so check digit = 0
        var document = Document.Create("12345678909");

        document.Value.Should().Be("12345678909");
        document.Value[9].Should().Be('0');
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 8: CPF Validation Algorithm
    /// **Validates: Requirements 3.1, 3.8**
    /// 
    /// Verifies that the algorithm correctly handles the case where remainder >= 2
    /// (check digit should be 11 - remainder).
    /// </summary>
    [Fact]
    public void ValidCpf_WhenRemainderGreaterOrEqual2_CheckDigitShouldBe11MinusRemainder()
    {
        // CPF 52998224725 - verify the algorithm
        var document = Document.Create("52998224725");

        document.Value.Should().Be("52998224725");

        // Verify first check digit
        var digits = document.Value.Select(c => int.Parse(c.ToString())).ToArray();
        var sum1 = 0;
        for (int i = 0; i < 9; i++)
            sum1 += digits[i] * (10 - i);
        var remainder1 = sum1 % 11;
        var expectedFirst = remainder1 < 2 ? 0 : 11 - remainder1;
        digits[9].Should().Be(expectedFirst);

        // Verify second check digit
        var sum2 = 0;
        for (int i = 0; i < 10; i++)
            sum2 += digits[i] * (11 - i);
        var remainder2 = sum2 % 11;
        var expectedSecond = remainder2 < 2 ? 0 : 11 - remainder2;
        digits[10].Should().Be(expectedSecond);
    }

    #endregion
}
