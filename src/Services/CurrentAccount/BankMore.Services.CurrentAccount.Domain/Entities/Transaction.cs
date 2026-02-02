using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.CurrentAccount.Domain.Entities;

/// <summary>
/// Represents a financial transaction on a current account.
/// A transaction can be either a Credit (deposit) or Debit (withdrawal).
/// </summary>
public class Transaction : Entity
{
    /// <summary>
    /// Gets the unique identifier of the account this transaction belongs to.
    /// </summary>
    public Guid AccountId { get; private set; }

    /// <summary>
    /// Gets the type of transaction (Credit or Debit).
    /// </summary>
    public TransactionType Type { get; private set; }

    /// <summary>
    /// Gets the monetary amount of the transaction.
    /// </summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>
    /// Gets the UTC date and time when the transaction was created.
    /// </summary>
    public DateTime TransactionDate { get; private set; }

    /// <summary>
    /// Gets the unique request identifier for idempotency purposes.
    /// </summary>
    public string RequestId { get; private set; } = null!;

    /// <summary>
    /// Gets the optional description of the transaction.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Private constructor for EF Core.
    /// </summary>
    private Transaction() { }

    /// <summary>
    /// Creates a new Transaction instance with the specified parameters.
    /// </summary>
    /// <param name="accountId">The unique identifier of the account.</param>
    /// <param name="type">The type of transaction (Credit or Debit).</param>
    /// <param name="amount">The monetary amount of the transaction.</param>
    /// <param name="requestId">The unique request identifier for idempotency.</param>
    /// <param name="description">Optional description of the transaction.</param>
    /// <returns>A new Transaction instance.</returns>
    /// <exception cref="ArgumentException">Thrown when accountId is empty.</exception>
    /// <exception cref="ArgumentNullException">Thrown when amount or requestId is null.</exception>
    /// <exception cref="ArgumentException">Thrown when requestId is empty or whitespace.</exception>
    public static Transaction Create(
        Guid accountId,
        TransactionType type,
        Money amount,
        string requestId,
        string? description = null)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("AccountId cannot be empty.", nameof(accountId));

        ArgumentNullException.ThrowIfNull(amount);

        if (string.IsNullOrWhiteSpace(requestId))
            throw new ArgumentException("RequestId cannot be null or empty.", nameof(requestId));

        return new Transaction
        {
            AccountId = accountId,
            Type = type,
            Amount = amount,
            TransactionDate = DateTime.UtcNow,
            RequestId = requestId,
            Description = description
        };
    }
}
