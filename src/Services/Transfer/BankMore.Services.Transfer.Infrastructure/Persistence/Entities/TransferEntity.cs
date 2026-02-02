namespace BankMore.Services.Transfer.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence entity for the Transfer table.
/// Used by EF Core for database operations.
/// </summary>
public class TransferEntity
{
    /// <summary>
    /// Gets or sets the auto-incremented primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the unique transfer identifier (GUID).
    /// </summary>
    public required string TransferId { get; set; }

    /// <summary>
    /// Gets or sets the source account identifier (GUID).
    /// </summary>
    public required string SourceAccountId { get; set; }

    /// <summary>
    /// Gets or sets the source account number.
    /// </summary>
    public required string SourceAccountNumber { get; set; }

    /// <summary>
    /// Gets or sets the destination account number.
    /// </summary>
    public required string DestinationAccountNumber { get; set; }

    /// <summary>
    /// Gets or sets the transfer amount.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Gets or sets the transfer fee.
    /// </summary>
    public decimal Fee { get; set; }

    /// <summary>
    /// Gets or sets the total amount (amount + fee).
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Gets or sets the transfer status (Completed, Failed, RolledBack).
    /// </summary>
    public required string Status { get; set; }

    /// <summary>
    /// Gets or sets the transfer date and time.
    /// </summary>
    public DateTime TransferDate { get; set; }

    /// <summary>
    /// Gets or sets the unique request identifier for idempotency.
    /// </summary>
    public required string RequestId { get; set; }

    /// <summary>
    /// Gets or sets the optional transfer description.
    /// </summary>
    public string? Description { get; set; }
}
