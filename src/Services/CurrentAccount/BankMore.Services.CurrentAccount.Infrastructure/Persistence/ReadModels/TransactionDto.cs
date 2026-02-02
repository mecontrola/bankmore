namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;

/// <summary>
/// Data transfer object representing a transaction in read operations.
/// Used by Dapper for optimized transaction queries.
/// </summary>
public class TransactionDto
{
  /// <summary>
  /// Gets or sets the unique transaction identifier.
  /// </summary>
  public int Id { get; set; }

  /// <summary>
  /// Gets or sets the transaction type ('C' for Credit, 'D' for Debit).
  /// </summary>
  public string Type { get; set; } = string.Empty;

  /// <summary>
  /// Gets or sets the transaction amount.
  /// </summary>
  public decimal Amount { get; set; }

  /// <summary>
  /// Gets or sets the date and time when the transaction occurred.
  /// </summary>
  public DateTime TransactionDate { get; set; }

  /// <summary>
  /// Gets or sets the optional description of the transaction.
  /// </summary>
  public string? Description { get; set; }
}
