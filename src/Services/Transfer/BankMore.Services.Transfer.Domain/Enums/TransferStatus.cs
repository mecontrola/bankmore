namespace BankMore.Services.Transfer.Domain.Enums;

/// <summary>
/// Represents the status of a transfer operation.
/// </summary>
public enum TransferStatus
{
    /// <summary>
    /// Transfer is pending processing.
    /// </summary>
    Pending,

    /// <summary>
    /// Transfer completed successfully.
    /// </summary>
    Completed,

    /// <summary>
    /// Transfer failed during validation or execution.
    /// </summary>
    Failed,

    /// <summary>
    /// Transfer was rolled back after a partial failure.
    /// </summary>
    RolledBack
}
