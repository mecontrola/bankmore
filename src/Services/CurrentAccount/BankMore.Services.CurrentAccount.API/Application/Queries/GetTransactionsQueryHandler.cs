using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.API.Application.Queries;

/// <summary>
/// Handler for the GetTransactionsQuery.
/// Retrieves paginated transaction history using Dapper for optimized read operations.
/// </summary>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="GetTransactionsQueryHandler"/> class.
/// </remarks>
/// <param name="readRepository">The read repository for fetching transaction data using Dapper.</param>
public class GetTransactionsQueryHandler(ICurrentAccountReadRepository readRepository)
    : IQueryHandler<GetTransactionsQuery, GetTransactionsResult>
{
    private readonly ICurrentAccountReadRepository _readRepository = readRepository ?? throw new ArgumentNullException(nameof(readRepository));

    /// <summary>
    /// Handles the GetTransactionsQuery by retrieving paginated transactions from the database.
    /// </summary>
    /// <param name="query">The query containing the account ID and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The paginated result containing transaction history.</returns>
    /// <exception cref="DomainException">Thrown when the account is not found.</exception>
    public async Task<GetTransactionsResult> HandleAsync(GetTransactionsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.AccountId == Guid.Empty)
        {
            throw new DomainException("Account not found", "ACCOUNT_NOT_FOUND");
        }

        // First verify the account exists by checking balance (which validates account existence)
        var balanceResult = await _readRepository.GetBalanceAsync(query.AccountId, cancellationToken)
                         ?? throw new DomainException("Account not found", "ACCOUNT_NOT_FOUND");

        // Use Dapper-based read repository for optimized query
        var pagedResult = await _readRepository.GetTransactionsAsync(query.AccountId,
                                                                     query.Page,
                                                                     query.PageSize,
                                                                     cancellationToken);

        // Map TransactionDto to TransactionItem
        var items = pagedResult.Items
                               .Select(t => new TransactionItem(
                                   Id: t.Id,
                                   Type: t.Type,
                                   Amount: t.Amount,
                                   Currency: "BRL",
                                   TransactionDate: t.TransactionDate,
                                   Description: t.Description))
                               .ToList()
                               .AsReadOnly();

        return new GetTransactionsResult(
            Items: items,
            TotalCount: pagedResult.TotalCount,
            Page: pagedResult.Page,
            PageSize: pagedResult.PageSize,
            TotalPages: pagedResult.TotalPages);
    }
}
