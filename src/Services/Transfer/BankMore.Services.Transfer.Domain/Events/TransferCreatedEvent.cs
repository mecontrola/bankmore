using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.Transfer.Domain.Events;

/// <summary>
/// Domain event raised when a new transfer is created.
/// </summary>
/// <param name="TransferId">The unique identifier of the transfer.</param>
/// <param name="SourceAccountId">The source account identifier.</param>
/// <param name="DestinationAccountNumber">The destination account number.</param>
/// <param name="Amount">The transfer amount.</param>
/// <param name="Fee">The transfer fee.</param>
/// <param name="OccurredOn">The timestamp when the event occurred.</param>
public sealed record TransferCreatedEvent(
    Guid TransferId,
    Guid SourceAccountId,
    string DestinationAccountNumber,
    decimal Amount,
    decimal Fee,
    DateTime OccurredOn) : IDomainEvent;
