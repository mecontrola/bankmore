using BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repository interface for CurrentAccount read operations using Dapper.
/// Follows the CQRS pattern for optimized query operations.
/// </summary>
public interface ICurrentAccountReadRepository
{
  /// <summary>
  /// Gets the balance for an account using optimized SQL aggregation.
  /// Calculates balance as sum of credits minus sum of debits.
  /// </summary>
  /// <param name="accountId">The unique account identifier.</param>
  /// <param name="cancellationToken">Cancellation token.</param>
  /// <returns>The balance result if the account exists; otherwise, null.</returns>
  Task<BalanceResult?> GetBalanceAsync(Guid accountId, CancellationToken cancellationToken = default);

  /// <summary>
  /// Gets paginated transactions for an account.
  /// </summary>
  /// <param name="accountId">The unique account identifier.</param>
  /// <param name="page">The page number (1-based).</param>
  /// <param name="pageSize">The number of items per page.</param>
  /// <param name="cancellationToken">Cancellation token.</param>
  /// <returns>A paged result containing transactions.</returns>
  Task<PagedResult<TransactionDto>> GetTransactionsAsync(Guid accountId,
                                                         int page,
                                                         int pageSize,
                                                         CancellationToken cancellationToken = default);

  /// <summary>
  /// Gets account credentials by document (CPF) for authentication.
  /// </summary>
  /// <param name="document">The document (CPF) to search for.</param>
  /// <param name="cancellationToken">Cancellation token.</param>
  /// <returns>The account credentials if found; otherwise, null.</returns>
  Task<AccountCredentialsResult?> GetAccountByCredentialsAsync(string document, CancellationToken cancellationToken = default);
}
