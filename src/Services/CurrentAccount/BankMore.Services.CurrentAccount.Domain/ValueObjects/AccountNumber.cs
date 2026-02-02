using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BankMore.Services.CurrentAccount.Domain.ValueObjects;

/// <summary>
/// Represents a unique bank account number in the format XXXX-XXXXX.
/// The format consists of 4 digits, a hyphen, and 5 digits (e.g., "1234-56789").
/// </summary>
public sealed partial class AccountNumber : ValueObject
{
    /// <summary>
    /// Regular expression pattern for validating account number format.
    /// Format: 4 digits, hyphen, 5 digits (e.g., "1234-56789").
    /// </summary>
    private static readonly Regex FormatPattern = CreateFormatPattern();

    /// <summary>
    /// Gets the account number value in format XXXX-XXXXX.
    /// </summary>
    public string Value { get; private set; }

    private AccountNumber(string value) => Value = value;

    /// <summary>
    /// Creates a new AccountNumber instance from a string value.
    /// </summary>
    /// <param name="accountNumber">The account number string in format XXXX-XXXXX.</param>
    /// <returns>A valid AccountNumber instance.</returns>
    /// <exception cref="DomainException">
    /// Thrown when the account number is empty or doesn't match the required format.
    /// </exception>
    public static AccountNumber Create(string accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            throw new DomainException("Account number cannot be empty", "INVALID_ACCOUNT");

        if (!FormatPattern.IsMatch(accountNumber))
            throw new DomainException("Account number must be in format XXXX-XXXXX", "INVALID_ACCOUNT");

        return new(accountNumber);
    }

    /// <summary>
    /// Generates a new unique account number.
    /// The first part (4 digits) ranges from 0001 to 9999.
    /// The second part (5 digits) ranges from 00001 to 99999.
    /// </summary>
    /// <returns>A newly generated AccountNumber instance.</returns>
    public static AccountNumber Generate()
    {
        var random = new Random();
        var part1 = random.Next(1, 10000).ToString("D4");
        var part2 = random.Next(1, 100000).ToString("D5");
        return new AccountNumber($"{part1}-{part2}");
    }

    /// <summary>
    /// Gets the equality components for this value object.
    /// </summary>
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    /// <summary>
    /// Returns the string representation of the AccountNumber.
    /// </summary>
    public override string ToString() => Value;
    [GeneratedRegex(@"^\d{4}-\d{5}$", RegexOptions.Compiled)]
    private static partial Regex CreateFormatPattern();
}
