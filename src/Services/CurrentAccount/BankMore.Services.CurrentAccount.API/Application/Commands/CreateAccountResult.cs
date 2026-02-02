namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Result returned after successfully creating a new account.
/// </summary>
/// <param name="AccountId">The unique identifier (GUID) of the created account.</param>
/// <param name="AccountNumber">The account number in format XXXX-XXXXX.</param>
public record CreateAccountResult(Guid AccountId, string AccountNumber);
