using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Repositories;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.API.Application.Queries;

/// <summary>
/// Handler for the GetBalanceQuery.
/// Retrieves account balance using Dapper for optimized read operations.
/// </summary>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// Requirements: 7.5 - Use a single optimized SQL query aggregating credits and debits
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="GetBalanceQueryHandler"/> class.
/// </remarks>
/// <param name="readRepository">The read repository for fetching balance data using Dapper.</param>
public class GetBalanceQueryHandler(ICurrentAccountReadRepository readRepository) : IQueryHandler<GetBalanceQuery, GetBalanceResult>
{
    private readonly ICurrentAccountReadRepository _readRepository = readRepository ?? throw new ArgumentNullException(nameof(readRepository));

    /// <summary>
    /// Handles the GetBalanceQuery by retrieving the account balance from the database.
    /// </summary>
    /// <param name="query">The query containing the account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The balance result containing account details and current balance.</returns>
    /// <exception cref="DomainException">Thrown when the account is not found.</exception>
    public async Task<GetBalanceResult> HandleAsync(
        GetBalanceQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.AccountId == Guid.Empty)
        {
            throw new DomainException("Account not found", "ACCOUNT_NOT_FOUND");
        }

        // Use Dapper-based read repository for optimized query
        var balanceResult = await _readRepository.GetBalanceAsync(query.AccountId, cancellationToken)
                         ?? throw new DomainException("Account not found", "ACCOUNT_NOT_FOUND");

        return new GetBalanceResult(
            AccountId: balanceResult.AccountId,
            AccountNumber: balanceResult.AccountNumber,
            Name: balanceResult.Name,
            Balance: balanceResult.Balance,
            Currency: balanceResult.Currency,
            LastUpdated: null); // LastUpdated is not currently returned by the read repository
    }
}
