namespace BankMore.Services.Transfer.Infrastructure.Persistence.Repositories;

/// <summary>
/// Dapper-based read repository for transfer queries.
/// </summary>
public class TransferReadRepository : ITransferReadRepository
{
    private readonly IReadDbContext _dbContext;

    public TransferReadRepository(IReadDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<TransferReadModel?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT Id, TransferId, SourceAccountId, SourceAccountNumber, DestinationAccountNumber,
                   Amount, Fee, TotalAmount, Status, TransferDate, RequestId, Description
            FROM Transfer
            WHERE Id = @Id";

        return await _dbContext.QueryFirstOrDefaultAsync<TransferReadModel>(sql, new { Id = id }, ct);
    }

    public async Task<TransferReadModel?> GetByTransferIdAsync(Guid transferId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT Id, TransferId, SourceAccountId, SourceAccountNumber, DestinationAccountNumber,
                   Amount, Fee, TotalAmount, Status, TransferDate, RequestId, Description
            FROM Transfer
            WHERE TransferId = @TransferId";

        return await _dbContext.QueryFirstOrDefaultAsync<TransferReadModel>(sql, new { TransferId = transferId.ToString() }, ct);
    }

    public async Task<IEnumerable<TransferReadModel>> GetBySourceAccountIdAsync(Guid sourceAccountId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT Id, TransferId, SourceAccountId, SourceAccountNumber, DestinationAccountNumber,
                   Amount, Fee, TotalAmount, Status, TransferDate, RequestId, Description
            FROM Transfer
            WHERE SourceAccountId = @SourceAccountId
            ORDER BY TransferDate DESC";

        return await _dbContext.QueryAsync<TransferReadModel>(sql, new { SourceAccountId = sourceAccountId.ToString() }, ct);
    }
}
