using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.CurrentAccount.API.Application.Queries;

/// <summary>
/// Query to retrieve paginated transactions for a specific account.
/// Uses Dapper for optimized read operations following CQRS pattern.
/// </summary>
/// <param name="AccountId">The unique identifier (GUID) of the account to query.</param>
/// <param name="Page">The page number (1-based).</param>
/// <param name="PageSize">The number of items per page.</param>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// </remarks>
public record GetTransactionsQuery(Guid AccountId, int Page, int PageSize) : IQuery<GetTransactionsResult>;
