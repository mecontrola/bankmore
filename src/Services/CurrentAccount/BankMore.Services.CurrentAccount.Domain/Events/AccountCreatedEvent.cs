using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.CurrentAccount.Domain.Events;

/// <summary>
/// Domain event raised when a new current account is created.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="AccountCreatedEvent"/> class.
/// </remarks>
/// <param name="accountId">The unique identifier of the created account.</param>
/// <param name="accountNumber">The account number of the created account.</param>
public sealed class AccountCreatedEvent(Guid accountId, string accountNumber) : IDomainEvent
{
    /// <summary>
    /// Gets the unique identifier of the created account.
    /// </summary>
    public Guid AccountId { get; } = accountId;

    /// <summary>
    /// Gets the account number of the created account.
    /// </summary>
    public string AccountNumber { get; } = accountNumber;

    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
