using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.CurrentAccount.API.Application.Queries;

/// <summary>
/// Query to retrieve the balance for a specific account.
/// Uses Dapper for optimized read operations following CQRS pattern.
/// </summary>
/// <param name="AccountId">The unique identifier (GUID) of the account to query.</param>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// Requirements: 7.5 - Use a single optimized SQL query aggregating credits and debits
/// </remarks>
public record GetBalanceQuery(Guid AccountId) : IQuery<GetBalanceResult>;
