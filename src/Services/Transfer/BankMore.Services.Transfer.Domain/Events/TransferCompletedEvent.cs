using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.Transfer.Domain.Events;

/// <summary>
/// Domain event raised when a transfer is completed successfully.
/// </summary>
/// <param name="TransferId">The unique identifier of the transfer.</param>
/// <param name="SourceAccountId">The source account identifier.</param>
/// <param name="SourceAccountNumber">The source account number.</param>
/// <param name="DestinationAccountNumber">The destination account number.</param>
/// <param name="Amount">The transfer amount.</param>
/// <param name="Fee">The transfer fee.</param>
/// <param name="CompletedAt">The timestamp when the transfer was completed.</param>
public sealed record TransferCompletedEvent(
    Guid TransferId,
    Guid SourceAccountId,
    string SourceAccountNumber,
    string DestinationAccountNumber,
    decimal Amount,
    decimal Fee,
    DateTime CompletedAt) : IDomainEvent
{
    /// <summary>
    /// Gets the timestamp when the event occurred.
    /// </summary>
    public DateTime OccurredOn => CompletedAt;
}
