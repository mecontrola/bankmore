using BankMore.Shared.Application.CQRS;

namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Command to execute a transaction (credit or debit) on an account.
/// </summary>
/// <param name="AccountId">The unique identifier (GUID) of the account.</param>
/// <param name="Type">The transaction type: "Credit" or "Debit".</param>
/// <param name="Amount">The monetary amount of the transaction (must be positive).</param>
/// <param name="Description">Optional description of the transaction.</param>
/// <param name="RequestId">The unique request identifier for idempotency.</param>
/// <remarks>
/// Requirements: 4.1 - Add amount to balance for credits
/// Requirements: 4.2 - Verify sufficient balance for debits
/// Requirements: 4.3 - Reject with INSUFFICIENT_FUNDS if debit exceeds balance
/// Requirements: 4.5 - Persist transaction immediately
/// </remarks>
public record ExecuteTransactionCommand(Guid AccountId, string Type, decimal Amount, string? Description, string RequestId) : ICommand<ExecuteTransactionResult>;
