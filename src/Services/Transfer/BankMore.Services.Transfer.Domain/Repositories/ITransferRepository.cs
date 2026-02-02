using System;
using System.Threading;
using System.Threading.Tasks;
using TransferEntity = BankMore.Services.Transfer.Domain.Aggregates.Transfer;

namespace BankMore.Services.Transfer.Domain.Repositories;

/// <summary>
/// Repository interface for Transfer aggregate write operations.
/// Follows the Repository pattern for CQRS command side.
/// </summary>
public interface ITransferRepository
{
    /// <summary>
    /// Gets a Transfer by its unique identifier (TransferId GUID).
    /// </summary>
    /// <param name="transferId">The unique transfer identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The Transfer if found; otherwise, null.</returns>
    Task<TransferEntity?> GetByIdAsync(Guid transferId, CancellationToken ct = default);

    /// <summary>
    /// Gets a Transfer by its request identifier for idempotency checks.
    /// </summary>
    /// <param name="requestId">The unique request identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The Transfer if found; otherwise, null.</returns>
    Task<TransferEntity?> GetByRequestIdAsync(string requestId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new Transfer to the repository.
    /// </summary>
    /// <param name="transfer">The transfer to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddAsync(TransferEntity transfer, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing Transfer in the repository.
    /// </summary>
    /// <param name="transfer">The transfer to update.</param>
    /// <param name="ct">Cancellation token.</param>
    Task UpdateAsync(TransferEntity transfer, CancellationToken ct = default);
}
