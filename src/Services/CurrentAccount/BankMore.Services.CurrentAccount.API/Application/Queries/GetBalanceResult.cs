namespace BankMore.Services.CurrentAccount.API.Application.Queries;

/// <summary>
/// Result returned from the GetBalanceQuery containing account balance details.
/// </summary>
/// <param name="AccountId">The unique identifier (GUID) of the account.</param>
/// <param name="AccountNumber">The account number in format XXXX-XXXXX.</param>
/// <param name="Name">The account holder's name.</param>
/// <param name="Balance">The current balance calculated from transactions.</param>
/// <param name="Currency">The currency code (default: BRL).</param>
/// <param name="LastUpdated">The timestamp of the last account update, if available.</param>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// Requirements: 7.5 - Use a single optimized SQL query aggregating credits and debits
/// </remarks>
public record GetBalanceResult(Guid AccountId, string AccountNumber, string Name, decimal Balance, string Currency, DateTime? LastUpdated);
