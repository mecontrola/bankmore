using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.CurrentAccount.Domain.Events;

/// <summary>
/// Domain event raised when a current account is deactivated.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="AccountDeactivatedEvent"/> class.
/// </remarks>
/// <param name="accountId">The unique identifier of the deactivated account.</param>
public sealed class AccountDeactivatedEvent(Guid accountId) : IDomainEvent
{
    /// <summary>
    /// Gets the unique identifier of the deactivated account.
    /// </summary>
    public Guid AccountId { get; } = accountId;

    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}
