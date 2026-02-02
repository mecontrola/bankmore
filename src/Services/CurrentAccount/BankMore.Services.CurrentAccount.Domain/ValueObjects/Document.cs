using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace BankMore.Services.CurrentAccount.Domain.ValueObjects;

/// <summary>
/// Represents a Brazilian CPF (Cadastro de Pessoas Físicas) document.
/// A CPF is an 11-digit taxpayer identification number used in Brazil.
/// </summary>
public sealed class Document : ValueObject
{
    /// <summary>
    /// Gets the raw 11-digit CPF value (digits only, no formatting).
    /// </summary>
    public string Value { get; private set; }

    private Document(string value) => Value = value;

    /// <summary>
    /// Creates a new Document instance from a CPF string.
    /// The input can contain formatting characters (dots and hyphens) which will be stripped.
    /// </summary>
    /// <param name="cpf">The CPF string to validate and create a Document from.</param>
    /// <returns>A valid Document instance.</returns>
    /// <exception cref="DomainException">
    /// Thrown when the CPF is empty, doesn't have 11 digits, or fails validation.
    /// </exception>
    public static Document Create(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            throw new DomainException("Document cannot be empty", "INVALID_DOCUMENT");

        var cleaned = new string([.. cpf.Where(char.IsDigit)]);

        if (cleaned.Length != 11)
            throw new DomainException("Document must have 11 digits", "INVALID_DOCUMENT");

        if (!IsValidCpf(cleaned))
            throw new DomainException("Invalid CPF", "INVALID_DOCUMENT");

        return new Document(cleaned);
    }

    /// <summary>
    /// Creates an anonymized Document instance for LGPD compliance.
    /// Used when personal data needs to be pseudonymized while preserving record structure.
    /// </summary>
    /// <returns>A Document with all zeros (00000000000).</returns>
    public static Document CreateAnonymized()
        => new("00000000000");

    /// <summary>
    /// Creates a pseudonymized Document using SHA-256 hash for LGPD compliance.
    /// The original CPF value is hashed to create a deterministic but irreversible identifier.
    /// </summary>
    /// <param name="originalValue">The original CPF value to pseudonymize.</param>
    /// <returns>A Document with the first 11 characters of the SHA-256 hash (digits only).</returns>
    public static Document CreatePseudonymized(string originalValue)
    {
        if (string.IsNullOrWhiteSpace(originalValue))
            return new Document("00000000000");

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(originalValue));
        var hashHex = Convert.ToHexString(hashBytes).ToLowerInvariant();

        // Extract only digits from the hash to create a valid 11-digit pseudonymized document
        var digitsOnly = new string([.. hashHex.Where(char.IsDigit).Take(11)]);

        // Pad with zeros if not enough digits (unlikely with SHA-256)
        if (digitsOnly.Length < 11)
            digitsOnly = digitsOnly.PadRight(11, '0');

        return new Document(digitsOnly);
    }

    /// <summary>
    /// Validates a CPF using the Brazilian standard algorithm.
    /// The algorithm validates both check digits (10th and 11th positions).
    /// </summary>
    /// <param name="cpf">The 11-digit CPF string to validate.</param>
    /// <returns>True if the CPF is valid; otherwise, false.</returns>
    private static bool IsValidCpf(string cpf)
    {
        // Reject CPFs where all digits are the same (e.g., 11111111111)
        if (cpf.Distinct().Count() == 1) return false;

        var digits = cpf.Select(c => int.Parse(c.ToString())).ToArray();

        // First check digit validation
        // Sum = d[0]*10 + d[1]*9 + d[2]*8 + ... + d[8]*2
        var sum1 = 0;
        for (int i = 0; i < 9; i++)
            sum1 += digits[i] * (10 - i);

        var remainder1 = sum1 % 11;
        var checkDigit1 = remainder1 < 2 ? 0 : 11 - remainder1;

        if (digits[9] != checkDigit1) return false;

        // Second check digit validation
        // Sum = d[0]*11 + d[1]*10 + d[2]*9 + ... + d[9]*2
        var sum2 = 0;
        for (int i = 0; i < 10; i++)
            sum2 += digits[i] * (11 - i);

        var remainder2 = sum2 % 11;
        var checkDigit2 = remainder2 < 2 ? 0 : 11 - remainder2;

        return digits[10] == checkDigit2;
    }

    /// <summary>
    /// Returns a masked version of the CPF for display purposes.
    /// Format: XXX***XX (first 3 digits, 3 asterisks, last 2 digits).
    /// </summary>
    /// <returns>The masked CPF string.</returns>
    public string ToMasked()
        => $"{Value[..3]}***{Value[^2..]}";

    /// <summary>
    /// Gets the equality components for this value object.
    /// </summary>
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    /// <summary>
    /// Returns the string representation of the Document (the raw CPF value).
    /// </summary>
    public override string ToString()
        => Value;
}
