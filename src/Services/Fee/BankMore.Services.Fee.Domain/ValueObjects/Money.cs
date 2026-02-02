using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.Fee.Domain.ValueObjects;

/// <summary>
/// Value object representing a monetary amount.
/// </summary>
public sealed class Money : ValueObject
{
    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    /// <summary>
    /// Creates a new Money value object.
    /// </summary>
    public static Money Create(decimal amount, string currency = "BRL")
    {
        if (amount < 0)
            throw new DomainException("Amount cannot be negative", "INVALID_VALUE");

        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("Currency cannot be empty", "INVALID_CURRENCY");

        return new Money(Math.Round(amount, 2), currency.ToUpperInvariant());
    }

    /// <summary>
    /// Creates a zero Money value.
    /// </summary>
    public static Money Zero(string currency = "BRL") => new(0, currency);

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}
