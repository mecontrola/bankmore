namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;

/// <summary>
/// Read model representing the balance query result.
/// Used by Dapper for optimized balance queries.
/// </summary>
public class BalanceResult
{
  /// <summary>
  /// Gets or sets the unique account identifier.
  /// </summary>
  public Guid AccountId { get; set; }

  /// <summary>
  /// Gets or sets the account number in format XXXX-XXXXX.
  /// </summary>
  public string AccountNumber { get; set; } = string.Empty;

  /// <summary>
  /// Gets or sets the account holder's name.
  /// </summary>
  public string Name { get; set; } = string.Empty;

  /// <summary>
  /// Gets or sets the current balance calculated from transactions.
  /// </summary>
  public decimal Balance { get; set; }

  /// <summary>
  /// Gets or sets the currency code (default: BRL).
  /// </summary>
  public string Currency { get; set; } = "BRL";
}
