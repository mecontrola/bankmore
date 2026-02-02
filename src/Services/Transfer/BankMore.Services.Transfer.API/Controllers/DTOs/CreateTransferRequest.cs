using System.ComponentModel.DataAnnotations;

namespace BankMore.Services.Transfer.API.Controllers.DTOs;

/// <summary>
/// Request DTO for creating a transfer.
/// </summary>
public record CreateTransferRequest(
    [Required] string RequestId,
    [Required] string DestinationAccountNumber,
    [Required][Range(0.01, double.MaxValue)] decimal Amount,
    string? Description);
