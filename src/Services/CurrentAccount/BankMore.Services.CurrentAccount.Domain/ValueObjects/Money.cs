using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;
using System;
using System.Collections.Generic;

namespace BankMore.Services.CurrentAccount.Domain.ValueObjects;

/// <summary>
/// Represents a monetary value with currency.
/// Money is a value object that enforces positive amounts and provides currency formatting.
/// </summary>
public sealed class Money : ValueObject
{
    /// <summary>
    /// Gets the monetary amount.
    /// </summary>
    public decimal Amount { get; private set; }

    /// <summary>
    /// Gets the currency code. Defaults to "BRL" (Brazilian Real).
    /// </summary>
    public string Currency { get; private set; } = "BRL";

    private Money(decimal amount, string currency = "BRL")
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>
    /// Creates a new Money instance with the specified amount.
    /// </summary>
    /// <param name="amount">The monetary amount. Must be positive (greater than zero).</param>
    /// <param name="currency">The currency code. Defaults to "BRL".</param>
    /// <returns>A valid Money instance.</returns>
    /// <exception cref="DomainException">
    /// Thrown when the amount is zero or negative.
    /// </exception>
    public static Money Create(decimal amount, string currency = "BRL")
    {
        if (amount <= 0)
            throw new DomainException("Amount must be positive", "INVALID_AMOUNT");

        return new Money(Math.Round(amount, 2), currency);
    }

    /// <summary>
    /// Creates a Money instance representing zero value.
    /// </summary>
    /// <param name="currency">The currency code. Defaults to "BRL".</param>
    /// <returns>A Money instance with Amount = 0.</returns>
    public static Money Zero(string currency = "BRL") => new(0, currency);

    /// <summary>
    /// Adds another Money value to this one.
    /// </summary>
    /// <param name="other">The Money value to add.</param>
    /// <returns>A new Money instance with the sum of both amounts.</returns>
    /// <exception cref="ArgumentNullException">Thrown when other is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when currencies don't match.</exception>
    public Money Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot add money with different currencies: {Currency} and {other.Currency}");

        return new Money(Math.Round(Amount + other.Amount, 2), Currency);
    }

    /// <summary>
    /// Subtracts another Money value from this one.
    /// </summary>
    /// <param name="other">The Money value to subtract.</param>
    /// <returns>A new Money instance with the difference.</returns>
    /// <exception cref="ArgumentNullException">Thrown when other is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when currencies don't match.</exception>
    /// <exception cref="DomainException">Thrown when the result would be negative.</exception>
    public Money Subtract(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot subtract money with different currencies: {Currency} and {other.Currency}");

        var result = Amount - other.Amount;
        if (result < 0)
            throw new DomainException("Subtraction would result in negative amount", "INVALID_AMOUNT");

        return new Money(Math.Round(result, 2), Currency);
    }

    /// <summary>
    /// Gets the equality components for this value object.
    /// </summary>
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    /// <summary>
    /// Returns a string representation of the Money value with currency formatting.
    /// Format: "BRL 1,234.56"
    /// </summary>
    public override string ToString()
        => $"{Currency} {Amount:N2}";
}
