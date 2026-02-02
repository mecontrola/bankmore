using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Handler for the ExecuteTransactionCommand.
/// Processes credit and debit transactions on accounts with validation.
/// </summary>
/// <remarks>
/// Requirements: 4.1 - Add amount to balance for credits
/// Requirements: 4.2 - Verify sufficient balance for debits
/// Requirements: 4.3 - Reject with INSUFFICIENT_FUNDS if debit exceeds balance
/// Requirements: 4.5 - Persist transaction immediately
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="ExecuteTransactionCommandHandler"/> class.
/// </remarks>
/// <param name="accountRepository">The repository for account operations.</param>
public class ExecuteTransactionCommandHandler(ICurrentAccountRepository accountRepository)
    : ICommandHandler<ExecuteTransactionCommand, ExecuteTransactionResult>
{
    private readonly ICurrentAccountRepository _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));

    /// <summary>
    /// Handles the transaction execution command.
    /// </summary>
    /// <param name="command">The command containing transaction details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result containing the transaction ID, new balance, and transaction date.</returns>
    /// <exception cref="DomainException">Thrown when the account is not found, inactive, or has insufficient funds.</exception>
    public async Task<ExecuteTransactionResult> HandleAsync(ExecuteTransactionCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Validate request ID
        if (string.IsNullOrWhiteSpace(command.RequestId))
        {
            throw new DomainException("Request ID is required", "INVALID_REQUEST");
        }

        // Validate amount
        if (command.Amount <= 0)
        {
            throw new DomainException("Amount must be positive", "INVALID_VALUE");
        }

        // Parse transaction type
        var transactionType = ParseTransactionType(command.Type);

        // Fetch account from repository
        var account = await _accountRepository.GetByIdAsync(command.AccountId, cancellationToken)
                   ?? throw new DomainException("Account not found", "INVALID_ACCOUNT");

        // Account active validation is handled by the domain (AddTransaction throws if inactive)
        // Balance check for debits is also handled by the domain

        // Create Money value object
        var amount = Money.Create(command.Amount);

        // Add transaction to account (domain validates active status and balance for debits)
        account.AddTransaction(transactionType, amount, command.RequestId, command.Description);

        // Save changes to persist the transaction
        await _accountRepository.UpdateAsync(account, cancellationToken);

        // Get the last transaction (the one we just added)
        var transaction = account.Transactions.Last();

        // Calculate new balance
        var newBalance = account.CalculateBalance();

        return new(transaction.Id, newBalance.Amount, transaction.TransactionDate);
    }

    /// <summary>
    /// Parses the transaction type string to the TransactionType enum.
    /// </summary>
    /// <param name="type">The transaction type string ("Credit" or "Debit").</param>
    /// <returns>The parsed TransactionType enum value.</returns>
    /// <exception cref="DomainException">Thrown when the type is invalid.</exception>
    private static TransactionType ParseTransactionType(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new DomainException("Transaction type is required", "INVALID_TYPE");
        }

        return type.ToUpperInvariant() switch
        {
            "CREDIT" or "C" => TransactionType.Credit,
            "DEBIT" or "D" => TransactionType.Debit,
            _ => throw new DomainException($"Invalid transaction type: {type}. Must be 'Credit' or 'Debit'", "INVALID_TYPE")
        };
    }
}
