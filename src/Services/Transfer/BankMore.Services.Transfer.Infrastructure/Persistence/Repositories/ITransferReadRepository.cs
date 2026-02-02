namespace BankMore.Services.Transfer.Infrastructure.Persistence.Repositories;

/// <summary>
/// Read repository interface for transfer queries using Dapper.
/// </summary>
public interface ITransferReadRepository
{
    Task<TransferReadModel?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TransferReadModel?> GetByTransferIdAsync(Guid transferId, CancellationToken ct = default);
    Task<IEnumerable<TransferReadModel>> GetBySourceAccountIdAsync(Guid sourceAccountId, CancellationToken ct = default);
}

/// <summary>
/// Read model for transfer queries.
/// </summary>
public record TransferReadModel(
    int Id,
    Guid TransferId,
    Guid SourceAccountId,
    string SourceAccountNumber,
    string DestinationAccountNumber,
    decimal Amount,
    decimal Fee,
    decimal TotalAmount,
    string Status,
    DateTime TransferDate,
    string RequestId,
    string? Description);
