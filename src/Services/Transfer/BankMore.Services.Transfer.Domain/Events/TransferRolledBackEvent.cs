using BankMore.Shared.Domain;
using System;

namespace BankMore.Services.Transfer.Domain.Events;

/// <summary>
/// Domain event raised when a transfer is rolled back after a partial failure.
/// </summary>
/// <param name="TransferId">The unique identifier of the transfer.</param>
/// <param name="Reason">The reason for the rollback.</param>
/// <param name="OccurredOn">The timestamp when the event occurred.</param>
public sealed record TransferRolledBackEvent(
    Guid TransferId,
    string Reason,
    DateTime OccurredOn) : IDomainEvent;
