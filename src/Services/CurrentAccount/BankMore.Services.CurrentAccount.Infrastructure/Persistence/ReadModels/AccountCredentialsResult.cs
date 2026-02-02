namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;

/// <summary>
/// Read model representing account credentials for authentication.
/// Used by Dapper for optimized login queries.
/// </summary>
public class AccountCredentialsResult
{
  /// <summary>
  /// Gets or sets the unique account identifier.
  /// </summary>
  public Guid AccountId { get; set; }

  /// <summary>
  /// Gets or sets the hashed password for verification.
  /// </summary>
  public string PasswordHash { get; set; } = string.Empty;

  /// <summary>
  /// Gets or sets a value indicating whether the account is active.
  /// </summary>
  public bool IsActive { get; set; }
}
