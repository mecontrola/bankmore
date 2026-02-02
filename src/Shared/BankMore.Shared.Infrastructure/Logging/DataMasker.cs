using System.Linq;

namespace BankMore.Shared.Infrastructure.Logging;

/// <summary>
/// Provides methods for masking sensitive data in logs and displays.
/// </summary>
/// <remarks>
/// Implements Requirement 2.5: WHEN logging sensitive data, THE System SHALL mask personal information.
/// Property 7: Sensitive Data Masking - For any CPF string of 11 digits, the masking function 
/// should return a string in format "XXX***XX" where the first 3 and last 2 digits are visible 
/// and the middle 6 are replaced with asterisks.
/// </remarks>
public static class DataMasker
{
    /// <summary>
    /// Masks a CPF (Brazilian taxpayer ID) showing only the first 3 and last 2 digits.
    /// </summary>
    /// <param name="cpf">The CPF to mask. Can be formatted (XXX.XXX.XXX-XX) or unformatted (XXXXXXXXXXX).</param>
    /// <returns>
    /// A masked CPF in format "XXX***XX" where the first 3 and last 2 digits are visible.
    /// Returns null if input is null, empty string if input is empty, or the original value if invalid.
    /// </returns>
    /// <example>
    /// MaskCpf("12345678901") returns "123***01"
    /// MaskCpf("123.456.789-01") returns "123***01"
    /// </example>
    public static string? MaskCpf(string? cpf)
    {
        if (cpf is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(cpf))
        {
            return string.Empty;
        }

        // Remove all non-digit characters to handle both formatted and unformatted CPFs
        var digitsOnly = new string([.. cpf.Where(char.IsDigit)]);

        // CPF must have exactly 11 digits
        if (digitsOnly.Length != 11)
        {
            return cpf; // Return original if not a valid CPF format
        }

        // Format: XXX***XX (first 3 digits, 6 asterisks, last 2 digits)
        return $"{digitsOnly[..3]}***{digitsOnly[^2..]}";
    }

    /// <summary>
    /// Masks an email address showing only the first character and domain.
    /// </summary>
    /// <param name="email">The email address to mask.</param>
    /// <returns>
    /// A masked email in format "x***@domain.com" where only the first character of the local part is visible.
    /// Returns null if input is null, empty string if input is empty, or the original value if invalid.
    /// </returns>
    /// <example>
    /// MaskEmail("john.doe@example.com") returns "j***@example.com"
    /// MaskEmail("a@test.com") returns "a***@test.com"
    /// </example>
    public static string? MaskEmail(string? email)
    {
        if (email is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        var atIndex = email.IndexOf('@');

        // Invalid email format (no @ or @ at the start)
        if (atIndex <= 0)
        {
            return email; // Return original if not a valid email format
        }

        var localPart = email[..atIndex];
        var domain = email[atIndex..]; // Includes the @ symbol

        // Show first character of local part, mask the rest
        return $"{localPart[0]}***{domain}";
    }

    /// <summary>
    /// Masks a phone number showing only the last 4 digits.
    /// </summary>
    /// <param name="phone">The phone number to mask.</param>
    /// <returns>
    /// A masked phone number in format "***-***-XXXX" where only the last 4 digits are visible.
    /// Returns null if input is null, empty string if input is empty, or the original value if invalid.
    /// </returns>
    /// <example>
    /// MaskPhone("11987654321") returns "***-***-4321"
    /// MaskPhone("+55 11 98765-4321") returns "***-***-4321"
    /// MaskPhone("(11) 98765-4321") returns "***-***-4321"
    /// </example>
    public static string? MaskPhone(string? phone)
    {
        if (phone is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        // Remove all non-digit characters
        var digitsOnly = new string([.. phone.Where(char.IsDigit)]);

        // Need at least 4 digits to mask
        if (digitsOnly.Length < 4)
        {
            return phone; // Return original if not enough digits
        }

        // Show only the last 4 digits
        var lastFourDigits = digitsOnly[^4..];
        return $"***-***-{lastFourDigits}";
    }
}
