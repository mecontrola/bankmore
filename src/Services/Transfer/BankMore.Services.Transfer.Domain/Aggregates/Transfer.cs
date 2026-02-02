using BankMore.Services.Transfer.Domain.Enums;
using BankMore.Services.Transfer.Domain.Events;
using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;
using System;

namespace BankMore.Services.Transfer.Domain.Aggregates;

/// <summary>
/// Represents a fund transfer between two accounts.
/// This is the aggregate root for the Transfer bounded context.
/// </summary>
public class Transfer : Entity, IAggregateRoot
{
    /// <summary>
    /// Gets the unique transfer identifier (GUID).
    /// </summary>
    public Guid TransferId { get; private set; }

    /// <summary>
    /// Gets the source account identifier.
    /// </summary>
    public Guid SourceAccountId { get; private set; }

    /// <summary>
    /// Gets the source account number.
    /// </summary>
    public string SourceAccountNumber { get; private set; } = null!;

    /// <summary>
    /// Gets the destination account number.
    /// </summary>
    public string DestinationAccountNumber { get; private set; } = null!;

    /// <summary>
    /// Gets the transfer amount.
    /// </summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>
    /// Gets the transfer fee.
    /// </summary>
    public Money Fee { get; private set; } = null!;

    /// <summary>
    /// Gets the total amount (amount + fee).
    /// </summary>
    public Money TotalAmount { get; private set; } = null!;

    /// <summary>
    /// Gets the current status of the transfer.
    /// </summary>
    public TransferStatus Status { get; private set; }

    /// <summary>
    /// Gets the UTC date and time when the transfer was created.
    /// </summary>
    public DateTime TransferDate { get; private set; }

    /// <summary>
    /// Gets the unique request identifier for idempotency.
    /// </summary>
    public string RequestId { get; private set; } = null!;

    /// <summary>
    /// Gets the optional description of the transfer.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Private constructor for EF Core.
    /// </summary>
    private Transfer() { }

    /// <summary>
    /// Creates a new Transfer instance with the specified parameters.
    /// The transfer is created with Pending status.
    /// </summary>
    /// <param name="sourceAccountId">The source account identifier.</param>
    /// <param name="sourceAccountNumber">The source account number.</param>
    /// <param name="destinationAccountNumber">The destination account number.</param>
    /// <param name="amount">The transfer amount.</param>
    /// <param name="fee">The transfer fee.</param>
    /// <param name="requestId">The unique request identifier for idempotency.</param>
    /// <param name="description">Optional description of the transfer.</param>
    /// <returns>A new Transfer instance with Pending status.</returns>
    /// <exception cref="ArgumentException">Thrown when required string parameters are null or empty.</exception>
    /// <exception cref="ArgumentNullException">Thrown when amount or fee is null.</exception>
    public static Transfer Create(
        Guid sourceAccountId,
        string sourceAccountNumber,
        string destinationAccountNumber,
        Money amount,
        Money fee,
        string requestId,
        string? description = null)
    {
        if (sourceAccountId == Guid.Empty)
            throw new ArgumentException("Source account ID cannot be empty.", nameof(sourceAccountId));

        if (string.IsNullOrWhiteSpace(sourceAccountNumber))
            throw new ArgumentException("Source account number cannot be null or empty.", nameof(sourceAccountNumber));

        if (string.IsNullOrWhiteSpace(destinationAccountNumber))
            throw new ArgumentException("Destination account number cannot be null or empty.", nameof(destinationAccountNumber));

        ArgumentNullException.ThrowIfNull(amount);
        ArgumentNullException.ThrowIfNull(fee);

        if (string.IsNullOrWhiteSpace(requestId))
            throw new ArgumentException("Request ID cannot be null or empty.", nameof(requestId));

        var transfer = new Transfer
        {
            TransferId = Guid.NewGuid(),
            SourceAccountId = sourceAccountId,
            SourceAccountNumber = sourceAccountNumber,
            DestinationAccountNumber = destinationAccountNumber,
            Amount = amount,
            Fee = fee,
            TotalAmount = amount.Add(fee),
            Status = TransferStatus.Pending,
            TransferDate = DateTime.UtcNow,
            RequestId = requestId,
            Description = description
        };

        transfer.AddDomainEvent(new TransferCreatedEvent(
            transfer.TransferId,
            transfer.SourceAccountId,
            transfer.DestinationAccountNumber,
            transfer.Amount.Amount,
            transfer.Fee.Amount,
            transfer.TransferDate));

        return transfer;
    }

    /// <summary>
    /// Marks the transfer as completed.
    /// Can only be called when the transfer is in Pending status.
    /// </summary>
    /// <exception cref="DomainException">Thrown when the transfer is not in Pending status.</exception>
    public void MarkAsCompleted()
    {
        if (Status != TransferStatus.Pending)
            throw new DomainException(
                $"Cannot mark transfer as completed. Current status: {Status}",
                "INVALID_STATUS_TRANSITION");

        Status = TransferStatus.Completed;

        AddDomainEvent(new TransferCompletedEvent(
            TransferId,
            SourceAccountId,
            SourceAccountNumber,
            DestinationAccountNumber,
            Amount.Amount,
            Fee.Amount,
            DateTime.UtcNow));
    }

    /// <summary>
    /// Marks the transfer as failed.
    /// Can only be called when the transfer is in Pending status.
    /// </summary>
    /// <param name="reason">The reason for the failure.</param>
    /// <exception cref="DomainException">Thrown when the transfer is not in Pending status.</exception>
    public void MarkAsFailed(string? reason = null)
    {
        if (Status != TransferStatus.Pending)
            throw new DomainException(
                $"Cannot mark transfer as failed. Current status: {Status}",
                "INVALID_STATUS_TRANSITION");

        Status = TransferStatus.Failed;

        AddDomainEvent(new TransferFailedEvent(
            TransferId,
            reason ?? "Transfer failed",
            DateTime.UtcNow));
    }

    /// <summary>
    /// Marks the transfer as rolled back.
    /// Can only be called when the transfer is in Pending status.
    /// This is used when the destination credit fails after the source debit succeeded.
    /// </summary>
    /// <param name="reason">The reason for the rollback.</param>
    /// <exception cref="DomainException">Thrown when the transfer is not in Pending status.</exception>
    public void MarkAsRolledBack(string? reason = null)
    {
        if (Status != TransferStatus.Pending)
            throw new DomainException(
                $"Cannot mark transfer as rolled back. Current status: {Status}",
                "INVALID_STATUS_TRANSITION");

        Status = TransferStatus.RolledBack;

        AddDomainEvent(new TransferRolledBackEvent(
            TransferId,
            reason ?? "Transfer rolled back",
            DateTime.UtcNow));
    }
}
