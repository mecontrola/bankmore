using System.ComponentModel.DataAnnotations;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// Request DTO for executing a transaction (credit or debit).
/// </summary>
public class ExecuteTransactionRequest
{
    /// <summary>
    /// The transaction type: "Credit" or "Debit".
    /// </summary>
    [Required(ErrorMessage = "Type is required")]
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The monetary amount of the transaction (must be positive).
    /// </summary>
    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be positive")]
    public decimal Amount { get; set; }

    /// <summary>
    /// Optional description of the transaction.
    /// </summary>
    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
    public string? Description { get; set; }
}
