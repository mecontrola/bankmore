namespace BankMore.Services.Fee.Infrastructure.Persistence.Repositories;

/// <summary>
/// Read repository interface for Fee queries using Dapper.
/// </summary>
public interface IFeeReadRepository
{
    Task<FeeReadResult?> GetByTransferIdAsync(Guid transferId, CancellationToken ct = default);
}

/// <summary>
/// Result DTO for fee read operations.
/// </summary>
public record FeeReadResult(
    Guid TransferId,
    Guid AccountId,
    decimal FeeAmount,
    DateTime FeeDate,
    string Description);
