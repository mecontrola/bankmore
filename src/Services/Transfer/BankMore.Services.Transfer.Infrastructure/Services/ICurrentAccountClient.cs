namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Client interface for communicating with the Current Account API.
/// Provides methods for account validation and transaction execution.
/// </summary>
/// <remarks>
/// Requirements: 2.5 - Validate accounts by calling the Current_Account_API
/// Requirements: 5.1 - Debit the source account via Current_Account_API
/// Requirements: 5.2 - Credit the destination account via Current_Account_API
/// </remarks>
public interface ICurrentAccountClient
{
    /// <summary>
    /// Gets account information by account ID.
    /// </summary>
    /// <param name="accountId">The unique identifier of the account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Account information if found, null otherwise.</returns>
    Task<AccountInfo?> GetAccountByIdAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Gets account information by account number.
    /// </summary>
    /// <param name="accountNumber">The account number in format XXXX-XXXXX.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Account information if found, null otherwise.</returns>
    Task<AccountInfo?> GetAccountByNumberAsync(string accountNumber, CancellationToken ct = default);

    /// <summary>
    /// Gets the current balance of an account.
    /// </summary>
    /// <param name="accountId">The unique identifier of the account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The current balance of the account.</returns>
    Task<decimal> GetBalanceAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Debits (withdraws) an amount from an account.
    /// </summary>
    /// <param name="accountId">The unique identifier of the account to debit.</param>
    /// <param name="amount">The amount to debit.</param>
    /// <param name="requestId">The unique request ID for idempotency.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if the debit was successful, false otherwise.</returns>
    Task<bool> DebitAccountAsync(Guid accountId, decimal amount, string requestId, CancellationToken ct = default);

    /// <summary>
    /// Credits (deposits) an amount to an account.
    /// </summary>
    /// <param name="accountNumber">The account number to credit.</param>
    /// <param name="amount">The amount to credit.</param>
    /// <param name="requestId">The unique request ID for idempotency.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if the credit was successful, false otherwise.</returns>
    Task<bool> CreditAccountAsync(string accountNumber, decimal amount, string requestId, CancellationToken ct = default);
}

/// <summary>
/// Represents account information retrieved from the Current Account API.
/// </summary>
/// <param name="AccountId">The unique identifier of the account.</param>
/// <param name="AccountNumber">The account number in format XXXX-XXXXX.</param>
/// <param name="Name">The account holder's name.</param>
/// <param name="IsActive">Whether the account is active.</param>
public record AccountInfo(
    Guid AccountId,
    string AccountNumber,
    string Name,
    bool IsActive);
