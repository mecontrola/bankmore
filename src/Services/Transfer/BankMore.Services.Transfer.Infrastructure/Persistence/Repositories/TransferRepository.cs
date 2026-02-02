using BankMore.Services.Transfer.Domain.Enums;
using BankMore.Services.Transfer.Domain.Repositories;
using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Services.Transfer.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using TransferAggregate = BankMore.Services.Transfer.Domain.Aggregates.Transfer;

namespace BankMore.Services.Transfer.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for Transfer aggregate write operations.
/// Uses EF Core for all command (write) operations with full transaction support.
/// Handles mapping between domain Transfer aggregate and persistence TransferEntity.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="TransferRepository"/> class.
/// </remarks>
/// <param name="context">The EF Core write database context.</param>
public class TransferRepository(TransferWriteDbContext context) : ITransferRepository
{
    private readonly TransferWriteDbContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <inheritdoc />
    public async Task<TransferAggregate?> GetByIdAsync(Guid transferId, CancellationToken ct = default)
    {
        var entity = await _context.Transfers
            .FirstOrDefaultAsync(t => t.TransferId == transferId.ToString(), ct);

        return entity is null ? null : MapToDomain(entity);
    }

    /// <inheritdoc />
    public async Task<TransferAggregate?> GetByRequestIdAsync(string requestId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);

        var entity = await _context.Transfers
            .FirstOrDefaultAsync(t => t.RequestId == requestId, ct);

        return entity is null ? null : MapToDomain(entity);
    }

    /// <inheritdoc />
    public async Task AddAsync(TransferAggregate transfer, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transfer);

        var entity = MapToEntity(transfer);
        await _context.Transfers.AddAsync(entity, ct);
        await _context.SaveChangesAsync(ct);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(TransferAggregate transfer, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transfer);

        var entity = await _context.Transfers
            .FirstOrDefaultAsync(t => t.TransferId == transfer.TransferId.ToString(), ct)
            ?? throw new InvalidOperationException($"Transfer with ID {transfer.TransferId} not found.");

        // Update entity properties from domain aggregate
        UpdateEntityFromDomain(entity, transfer);

        _context.Transfers.Update(entity);
        await _context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Maps a persistence entity to a domain aggregate.
    /// Uses reflection to set private properties since the domain aggregate
    /// has private setters for encapsulation.
    /// </summary>
    /// <param name="entity">The persistence entity to map.</param>
    /// <returns>The domain aggregate.</returns>
    private static TransferAggregate MapToDomain(TransferEntity entity)
    {
        // Create a new Transfer instance using reflection to bypass private constructor
        var transfer = (TransferAggregate)Activator.CreateInstance(
            typeof(TransferAggregate),
            nonPublic: true)!;

        // Use reflection to set private properties
        var type = typeof(TransferAggregate);

        SetProperty(type, transfer, nameof(TransferAggregate.TransferId), Guid.Parse(entity.TransferId));
        SetProperty(type, transfer, nameof(TransferAggregate.SourceAccountId), Guid.Parse(entity.SourceAccountId));
        SetProperty(type, transfer, nameof(TransferAggregate.SourceAccountNumber), entity.SourceAccountNumber);
        SetProperty(type, transfer, nameof(TransferAggregate.DestinationAccountNumber), entity.DestinationAccountNumber);
        SetProperty(type, transfer, nameof(TransferAggregate.Amount), CreateMoneyFromAmount(entity.Amount));
        SetProperty(type, transfer, nameof(TransferAggregate.Fee), CreateMoneyFromAmount(entity.Fee));
        SetProperty(type, transfer, nameof(TransferAggregate.TotalAmount), CreateMoneyFromAmount(entity.TotalAmount));
        SetProperty(type, transfer, nameof(TransferAggregate.Status), Enum.Parse<TransferStatus>(entity.Status));
        SetProperty(type, transfer, nameof(TransferAggregate.TransferDate), entity.TransferDate);
        SetProperty(type, transfer, nameof(TransferAggregate.RequestId), entity.RequestId);
        SetProperty(type, transfer, nameof(TransferAggregate.Description), entity.Description);

        return transfer;
    }

    /// <summary>
    /// Creates a Money value object from a decimal amount.
    /// Handles zero amounts specially since Money.Create requires positive amounts.
    /// </summary>
    /// <param name="amount">The decimal amount.</param>
    /// <returns>A Money value object.</returns>
    private static Money CreateMoneyFromAmount(decimal amount)
    {
        return amount <= 0 ? Money.Zero() : Money.Create(amount);
    }

    /// <summary>
    /// Sets a property value using reflection.
    /// </summary>
    /// <param name="type">The type containing the property.</param>
    /// <param name="instance">The instance to set the property on.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value to set.</param>
    private static void SetProperty(Type type, object instance, string propertyName, object? value)
    {
        var property = type.GetProperty(propertyName);
        property?.SetValue(instance, value);
    }

    /// <summary>
    /// Maps a domain aggregate to a persistence entity.
    /// </summary>
    /// <param name="transfer">The domain aggregate to map.</param>
    /// <returns>The persistence entity.</returns>
    private static TransferEntity MapToEntity(TransferAggregate transfer)
    {
        return new TransferEntity
        {
            TransferId = transfer.TransferId.ToString(),
            SourceAccountId = transfer.SourceAccountId.ToString(),
            SourceAccountNumber = transfer.SourceAccountNumber,
            DestinationAccountNumber = transfer.DestinationAccountNumber,
            Amount = transfer.Amount.Amount,
            Fee = transfer.Fee.Amount,
            TotalAmount = transfer.TotalAmount.Amount,
            Status = transfer.Status.ToString(),
            TransferDate = transfer.TransferDate,
            RequestId = transfer.RequestId,
            Description = transfer.Description
        };
    }

    /// <summary>
    /// Updates an existing entity from a domain aggregate.
    /// </summary>
    /// <param name="entity">The entity to update.</param>
    /// <param name="transfer">The domain aggregate with updated values.</param>
    private static void UpdateEntityFromDomain(TransferEntity entity, TransferAggregate transfer)
    {
        entity.SourceAccountId = transfer.SourceAccountId.ToString();
        entity.SourceAccountNumber = transfer.SourceAccountNumber;
        entity.DestinationAccountNumber = transfer.DestinationAccountNumber;
        entity.Amount = transfer.Amount.Amount;
        entity.Fee = transfer.Fee.Amount;
        entity.TotalAmount = transfer.TotalAmount.Amount;
        entity.Status = transfer.Status.ToString();
        entity.TransferDate = transfer.TransferDate;
        entity.RequestId = transfer.RequestId;
        entity.Description = transfer.Description;
    }
}
