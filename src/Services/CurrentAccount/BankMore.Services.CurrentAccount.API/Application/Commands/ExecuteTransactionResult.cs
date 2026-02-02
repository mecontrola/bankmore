namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Result returned after successfully executing a transaction.
/// </summary>
/// <param name="TransactionId">The unique identifier of the created transaction.</param>
/// <param name="NewBalance">The account balance after the transaction.</param>
/// <param name="TransactionDate">The UTC date and time when the transaction was processed.</param>
/// <remarks>
/// Requirements: 4.4 - Record transaction with type, amount, timestamp, and request ID
/// Requirements: 4.6 - Balance calculated as sum of credits minus sum of debits
/// </remarks>
public record ExecuteTransactionResult(int TransactionId, decimal NewBalance, DateTime TransactionDate);
