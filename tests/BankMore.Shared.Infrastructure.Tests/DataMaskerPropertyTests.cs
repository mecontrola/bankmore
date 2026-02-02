using BankMore.Shared.Infrastructure.Logging;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
/// **Validates: Requirements 2.5, 12.3**
/// 
/// Property 7: Sensitive Data Masking
/// *For any* CPF string of 11 digits, the masking function should return a string in format "XXX***XX" 
/// where the first 3 and last 2 digits are visible and the middle 6 are replaced with asterisks.
/// </summary>
public class DataMaskerPropertyTests
{
    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF string, the masked output should always be exactly 8 characters long
    /// (3 digits + 3 asterisks + 2 digits = "XXX***XX").
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithValid11DigitString_ShouldReturnExactly8Characters(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - Output format "XXX***XX" is exactly 8 characters
        return result != null && result.Length == 8;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF string, the first 3 characters of the masked output
    /// should match the first 3 digits of the input.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithValid11DigitString_FirstThreeDigitsShouldMatchInput(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - First 3 characters should match input's first 3 digits
        return result != null && result[..3] == cpf[..3];
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF string, the last 2 characters of the masked output
    /// should match the last 2 digits of the input.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithValid11DigitString_LastTwoDigitsShouldMatchInput(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - Last 2 characters should match input's last 2 digits
        return result != null && result[^2..] == cpf[^2..];
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF string, the middle portion of the masked output
    /// should be exactly "***" (3 asterisks replacing the middle 6 digits).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithValid11DigitString_MiddleShouldBeThreeAsterisks(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - Characters at positions 3, 4, 5 should be asterisks
        return result != null && result[3..6] == "***";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF string, the masked output should follow the exact format "XXX***XX"
    /// where X represents digits from the original CPF.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithValid11DigitString_ShouldMatchExpectedFormat(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - Complete format validation
        var expectedFormat = $"{cpf[..3]}***{cpf[^2..]}";
        return result == expectedFormat;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF string with formatting (dots and dashes),
    /// the masking function should extract digits and produce the same masked output.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithFormattedCpf_ShouldProduceSameResultAsUnformatted(
        byte d1, byte d2, byte d3, byte d4, byte d5, byte d6, byte d7, byte d8, byte d9, byte d10, byte d11)
    {
        // Generate digits 0-9
        var digits = new[]
        {
            (char)('0' + (d1 % 10)),
            (char)('0' + (d2 % 10)),
            (char)('0' + (d3 % 10)),
            (char)('0' + (d4 % 10)),
            (char)('0' + (d5 % 10)),
            (char)('0' + (d6 % 10)),
            (char)('0' + (d7 % 10)),
            (char)('0' + (d8 % 10)),
            (char)('0' + (d9 % 10)),
            (char)('0' + (d10 % 10)),
            (char)('0' + (d11 % 10))
        };

        var unformatted = new string(digits);
        var formatted = $"{digits[0]}{digits[1]}{digits[2]}.{digits[3]}{digits[4]}{digits[5]}.{digits[6]}{digits[7]}{digits[8]}-{digits[9]}{digits[10]}";

        // Act
        var resultUnformatted = DataMasker.MaskCpf(unformatted);
        var resultFormatted = DataMasker.MaskCpf(formatted);

        // Assert - Both should produce the same masked output
        return resultUnformatted == resultFormatted;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any null input, the masking function should return null.
    /// </summary>
    [Fact]
    public void MaskCpf_WithNull_ShouldReturnNull()
    {
        // Act
        var result = DataMasker.MaskCpf(null);

        // Assert
        result.Should().BeNull();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any empty or whitespace input, the masking function should return empty string.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool MaskCpf_WithEmptyOrWhitespace_ShouldReturnEmptyString(byte whitespaceCount)
    {
        // Generate whitespace strings of varying lengths (0-10)
        var count = whitespaceCount % 11;
        var whitespace = new string(' ', count);

        // Act
        var result = DataMasker.MaskCpf(whitespace);

        // Assert - Empty or whitespace should return empty string
        return result == string.Empty;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any string with fewer than 11 digits, the masking function should return the original value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithFewerThan11Digits_ShouldReturnOriginalValue(PositiveInt digitCount)
    {
        // Generate strings with 1-10 digits
        var count = (digitCount.Get % 10) + 1;
        var digits = string.Concat(Enumerable.Range(0, count).Select(i => (i % 10).ToString()));

        // Act
        var result = DataMasker.MaskCpf(digits);

        // Assert - Should return original value
        return result == digits;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any string with more than 11 digits, the masking function should return the original value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithMoreThan11Digits_ShouldReturnOriginalValue(PositiveInt extraDigits)
    {
        // Generate strings with 12-21 digits
        var count = 12 + (extraDigits.Get % 10);
        var digits = string.Concat(Enumerable.Range(0, count).Select(i => (i % 10).ToString()));

        // Act
        var result = DataMasker.MaskCpf(digits);

        // Assert - Should return original value
        return result == digits;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any non-numeric string that doesn't contain exactly 11 digits, 
    /// the masking function should return the original value (or empty string for whitespace-only).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithNonNumericString_ShouldReturnOriginalOrEmpty(NonEmptyString nonEmptyString)
    {
        var input = nonEmptyString.Get;

        // Skip if it happens to be exactly 11 digits
        var digitsOnly = new string([.. input.Where(char.IsDigit)]);
        if (digitsOnly.Length == 11)
            return true;

        // Act
        var result = DataMasker.MaskCpf(input);

        // Assert - Should return original value for invalid CPF, or empty string for whitespace-only
        if (string.IsNullOrWhiteSpace(input))
            return result == string.Empty;
        
        return result == input;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF, the masked output should never expose the middle 6 digits as a contiguous block.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithValid11DigitString_ShouldNotExposeMiddleDigitsAsBlock(
        byte d1,
        byte d2,
        byte d3,
        byte d4,
        byte d5,
        byte d6,
        byte d7,
        byte d8,
        byte d9,
        byte d10,
        byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Get the middle 6 digits that should be hidden
        var middleDigits = cpf.Substring(3, 6);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - The middle 6 digits should not appear as a contiguous block in the output
        return result != null && !result.Contains(middleDigits);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF, the masking function should be deterministic
    /// (same input always produces same output).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_ShouldBeDeterministic(
        byte d1,
        byte d2,
        byte d3,
        byte d4,
        byte d5,
        byte d6,
        byte d7,
        byte d8,
        byte d9,
        byte d10,
        byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act - Call multiple times
        var result1 = DataMasker.MaskCpf(cpf);
        var result2 = DataMasker.MaskCpf(cpf);
        var result3 = DataMasker.MaskCpf(cpf);

        // Assert - All results should be identical
        return result1 == result2 && result2 == result3;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF with various separator formats (spaces, dashes, dots, parentheses),
    /// the masking function should correctly extract digits and mask them.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_WithVariousSeparators_ShouldExtractDigitsAndMask(
        byte d1,
        byte d2,
        byte d3,
        byte d4,
        byte d5,
        byte d6,
        byte d7,
        byte d8,
        byte d9,
        byte d10,
        byte d11,
        byte separatorIndex)
    {
        // Generate digits 0-9
        var digits = new[]
        {
            (char)('0' + (d1 % 10)),
            (char)('0' + (d2 % 10)),
            (char)('0' + (d3 % 10)),
            (char)('0' + (d4 % 10)),
            (char)('0' + (d5 % 10)),
            (char)('0' + (d6 % 10)),
            (char)('0' + (d7 % 10)),
            (char)('0' + (d8 % 10)),
            (char)('0' + (d9 % 10)),
            (char)('0' + (d10 % 10)),
            (char)('0' + (d11 % 10))
        };

        var unformatted = new string(digits);

        // Various separator formats
        var formats = new[]
        {
            $"{digits[0]}{digits[1]}{digits[2]}-{digits[3]}{digits[4]}{digits[5]}-{digits[6]}{digits[7]}{digits[8]}-{digits[9]}{digits[10]}",
            $"{digits[0]}{digits[1]}{digits[2]} {digits[3]}{digits[4]}{digits[5]} {digits[6]}{digits[7]}{digits[8]} {digits[9]}{digits[10]}",
            $"({digits[0]}{digits[1]}{digits[2]}){digits[3]}{digits[4]}{digits[5]}{digits[6]}{digits[7]}{digits[8]}-{digits[9]}{digits[10]}",
            $"{digits[0]}{digits[1]}{digits[2]}/{digits[3]}{digits[4]}{digits[5]}/{digits[6]}{digits[7]}{digits[8]}/{digits[9]}{digits[10]}"
        };

        var formatted = formats[separatorIndex % formats.Length];

        // Act
        var resultUnformatted = DataMasker.MaskCpf(unformatted);
        var resultFormatted = DataMasker.MaskCpf(formatted);

        // Assert - Both should produce the same masked output
        return resultUnformatted == resultFormatted;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF, the output should only contain digits and asterisks.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_OutputShouldOnlyContainDigitsAndAsterisks(
        byte d1,
        byte d2,
        byte d3,
        byte d4,
        byte d5,
        byte d6,
        byte d7,
        byte d8,
        byte d9,
        byte d10,
        byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - Output should only contain digits (0-9) and asterisks (*)
        return result != null && result.All(c => char.IsDigit(c) || c == '*');
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 7: Sensitive Data Masking
    /// **Validates: Requirements 2.5, 12.3**
    /// 
    /// For any 11-digit CPF, the output should contain exactly 5 digits and 3 asterisks.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool MaskCpf_OutputShouldContainExactly5DigitsAnd3Asterisks(
        byte d1,
        byte d2,
        byte d3,
        byte d4,
        byte d5,
        byte d6,
        byte d7,
        byte d8,
        byte d9,
        byte d10,
        byte d11)
    {
        // Generate a valid 11-digit CPF string
        var cpf = GenerateCpfFromBytes(d1, d2, d3, d4, d5, d6, d7, d8, d9, d10, d11);

        // Act
        var result = DataMasker.MaskCpf(cpf);

        // Assert - Should have exactly 5 digits and 3 asterisks
        var digitCount = result?.Count(char.IsDigit) ?? 0;
        var asteriskCount = result?.Count(c => c == '*') ?? 0;

        return digitCount == 5 && asteriskCount == 3;
    }

    /// <summary>
    /// Helper method to generate a valid 11-digit CPF string from byte values.
    /// </summary>
    private static string GenerateCpfFromBytes(
        byte d1,
        byte d2,
        byte d3,
        byte d4,
        byte d5,
        byte d6,
        byte d7,
        byte d8,
        byte d9,
        byte d10,
        byte d11)
        => new([
            (char)('0' + (d1 % 10)),
            (char)('0' + (d2 % 10)),
            (char)('0' + (d3 % 10)),
            (char)('0' + (d4 % 10)),
            (char)('0' + (d5 % 10)),
            (char)('0' + (d6 % 10)),
            (char)('0' + (d7 % 10)),
            (char)('0' + (d8 % 10)),
            (char)('0' + (d9 % 10)),
            (char)('0' + (d10 % 10)),
            (char)('0' + (d11 % 10))
        ]);
}
