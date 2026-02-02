using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository implementation for CurrentAccount read operations using Dapper.
/// Uses optimized SQL queries for CQRS read side operations.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CurrentAccountReadRepository"/> class.
/// </remarks>
/// <param name="readDbContext">The Dapper read database context.</param>
public class CurrentAccountReadRepository(IReadDbContext readDbContext) : ICurrentAccountReadRepository
{
  private readonly IReadDbContext _readDbContext = readDbContext ?? throw new ArgumentNullException(nameof(readDbContext));

  /// <inheritdoc />
  public async Task<BalanceResult?> GetBalanceAsync(Guid accountId, CancellationToken cancellationToken = default)
  {
    // Optimized SQL query that calculates balance in a single query
    // using COALESCE to handle accounts with no transactions
    const string sql = @"
            SELECT 
                a.AccountId,
                a.AccountNumber,
                a.Name,
                COALESCE(
                    (SELECT SUM(CASE WHEN t.Type = 'C' THEN t.Amount ELSE 0 END) -
                            SUM(CASE WHEN t.Type = 'D' THEN t.Amount ELSE 0 END)
                     FROM [Transaction] t 
                     WHERE t.AccountId = a.AccountId), 
                    0
                ) AS Balance,
                'BRL' AS Currency
            FROM CurrentAccount a
            WHERE a.AccountId = @AccountId";

    return await _readDbContext.QueryFirstOrDefaultAsync<BalanceResult>(
        sql,
        new { AccountId = accountId },
        cancellationToken);
  }

  /// <inheritdoc />
  public async Task<PagedResult<TransactionDto>> GetTransactionsAsync(
      Guid accountId,
      int page,
      int pageSize,
      CancellationToken cancellationToken = default)
  {
    // Validate pagination parameters
    if (page < 1) page = 1;
    if (pageSize < 1) pageSize = 10;
    if (pageSize > 100) pageSize = 100;

    var offset = (page - 1) * pageSize;

    // Count total transactions for the account
    const string countSql = @"
            SELECT COUNT(*) 
            FROM [Transaction] 
            WHERE AccountId = @AccountId";

    var totalCount = await _readDbContext.QueryFirstOrDefaultAsync<int>(
        countSql,
        new { AccountId = accountId },
        cancellationToken);

    if (totalCount == 0)
      return PagedResult<TransactionDto>.Empty(page, pageSize);

    // Get paginated transactions ordered by date descending (most recent first)
    const string sql = @"
            SELECT 
                t.Id,
                t.Type,
                t.Amount,
                t.TransactionDate,
                t.Description
            FROM [Transaction] t
            WHERE t.AccountId = @AccountId
            ORDER BY t.TransactionDate DESC
            LIMIT @PageSize OFFSET @Offset";

    var transactions = await _readDbContext.QueryAsync<TransactionDto>(
        sql,
        new { AccountId = accountId, PageSize = pageSize, Offset = offset },
        cancellationToken);

    return new PagedResult<TransactionDto>
    {
      Items = transactions,
      TotalCount = totalCount,
      Page = page,
      PageSize = pageSize
    };
  }

  /// <inheritdoc />
  public async Task<AccountCredentialsResult?> GetAccountByCredentialsAsync(string document, CancellationToken cancellationToken = default)
  {
    if (string.IsNullOrWhiteSpace(document))
      return null;

    // Clean the document to only digits for comparison
    var cleanedDocument = new string([.. document.Where(char.IsDigit)]);

    const string sql = @"
            SELECT 
                AccountId,
                PasswordHash,
                IsActive
            FROM CurrentAccount
            WHERE Document = @Document";

    return await _readDbContext.QueryFirstOrDefaultAsync<AccountCredentialsResult>(
        sql,
        new { Document = cleanedDocument },
        cancellationToken);
  }
}
