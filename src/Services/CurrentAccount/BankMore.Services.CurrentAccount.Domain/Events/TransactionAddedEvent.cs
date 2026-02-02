using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.CurrentAccount.Domain.Events;

/// <summary>
/// Domain event raised when a transaction is added to an account.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="TransactionAddedEvent"/> class.
/// </remarks>
/// <param name="accountId">The unique identifier of the account.</param>
/// <param name="transactionId">The unique identifier of the transaction.</param>
/// <param name="type">The type of transaction.</param>
/// <param name="amount">The amount of the transaction.</param>
public sealed class TransactionAddedEvent(Guid accountId, int transactionId, TransactionType type, Money amount) : IDomainEvent
{
    /// <summary>
    /// Gets the unique identifier of the account.
    /// </summary>
    public Guid AccountId { get; } = accountId;

    /// <summary>
    /// Gets the unique identifier of the transaction.
    /// </summary>
    public int TransactionId { get; } = transactionId;

    /// <summary>
    /// Gets the type of transaction (Credit or Debit).
    /// </summary>
    public TransactionType Type { get; } = type;

    /// <summary>
    /// Gets the amount of the transaction.
    /// </summary>
    public Money Amount { get; } = amount;

    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
