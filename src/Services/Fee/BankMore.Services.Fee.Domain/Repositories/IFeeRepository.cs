using BankMore.Services.Fee.Domain.Entities;

namespace BankMore.Services.Fee.Domain.Repositories;

/// <summary>
/// Repository interface for Fee entity write operations.
/// </summary>
public interface IFeeRepository
{
    /// <summary>
    /// Gets a fee by transfer ID.
    /// </summary>
    Task<Entities.Fee?> GetByTransferIdAsync(Guid transferId, CancellationToken ct = default);

    /// <summary>
    /// Checks if a fee exists for the given transfer ID.
    /// </summary>
    Task<bool> ExistsAsync(Guid transferId, CancellationToken ct = default);

    /// <summary>
    /// Adds a new fee record.
    /// </summary>
    Task AddAsync(Entities.Fee fee, CancellationToken ct = default);
}
