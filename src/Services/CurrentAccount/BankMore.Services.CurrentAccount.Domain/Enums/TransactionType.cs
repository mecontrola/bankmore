namespace BankMore.Services.CurrentAccount.Domain.Enums;

/// <summary>
/// Represents the type of a financial transaction.
/// </summary>
public enum TransactionType
{
    /// <summary>
    /// Credit transaction - adds funds to the account (deposit).
    /// </summary>
    Credit = 'C',

    /// <summary>
    /// Debit transaction - removes funds from the account (withdrawal).
    /// </summary>
    Debit = 'D'
}
