using Dapper;

namespace BankMore.Services.Fee.Infrastructure.Persistence.Repositories;

/// <summary>
/// Dapper implementation of IFeeReadRepository for read operations.
/// </summary>
public class FeeReadRepository : IFeeReadRepository
{
    private readonly IReadDbContext _dbContext;

    public FeeReadRepository(IReadDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FeeReadResult?> GetByTransferIdAsync(Guid transferId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT TransferId, AccountId, FeeAmount, FeeDate, Description
            FROM Fee
            WHERE TransferId = @TransferId";

        using var connection = _dbContext.CreateConnection();
        var result = await connection.QuerySingleOrDefaultAsync<FeeReadModel>(
            sql,
            new { TransferId = transferId.ToString() });

        if (result == null)
            return null;

        return new FeeReadResult(
            Guid.Parse(result.TransferId),
            Guid.Parse(result.AccountId),
            result.FeeAmount,
            DateTime.Parse(result.FeeDate),
            result.Description);
    }

    private class FeeReadModel
    {
        public string TransferId { get; set; } = null!;
        public string AccountId { get; set; } = null!;
        public decimal FeeAmount { get; set; }
        public string FeeDate { get; set; } = null!;
        public string Description { get; set; } = null!;
    }
}
