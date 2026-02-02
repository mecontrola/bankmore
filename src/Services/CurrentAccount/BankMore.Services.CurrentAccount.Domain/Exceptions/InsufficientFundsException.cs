using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;

namespace BankMore.Services.CurrentAccount.Domain.Exceptions;

/// <summary>
/// Exception thrown when an account has insufficient funds for a debit transaction.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="InsufficientFundsException"/> class.
/// </remarks>
/// <param name="availableBalance">The available balance at the time of the failed transaction.</param>
/// <param name="requestedAmount">The requested amount that exceeded the available balance.</param>
public class InsufficientFundsException(Money availableBalance, Money requestedAmount)
    : DomainException($"Insufficient funds. Available: {availableBalance}, Requested: {requestedAmount}", "INSUFFICIENT_FUNDS")
{
    /// <summary>
    /// Gets the available balance at the time of the failed transaction.
    /// </summary>
    public Money AvailableBalance { get; } = availableBalance;

    /// <summary>
    /// Gets the requested amount that exceeded the available balance.
    /// </summary>
    public Money RequestedAmount { get; } = requestedAmount;
}
