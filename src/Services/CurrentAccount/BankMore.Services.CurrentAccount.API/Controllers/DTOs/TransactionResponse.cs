using System.Text.Json.Serialization;
using BankMore.Shared.Application.HAL;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// HAL response DTO for transaction execution result.
/// </summary>
public class TransactionResponse
{
    /// <summary>
    /// The unique identifier of the created transaction.
    /// </summary>
    [JsonPropertyName("transactionId")]
    public int TransactionId { get; set; }

    /// <summary>
    /// The account balance after the transaction.
    /// </summary>
    [JsonPropertyName("newBalance")]
    public decimal NewBalance { get; set; }

    /// <summary>
    /// The currency code (default: BRL).
    /// </summary>
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "BRL";

    /// <summary>
    /// The UTC date and time when the transaction was processed.
    /// </summary>
    [JsonPropertyName("transactionDate")]
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// HAL links for HATEOAS navigation.
    /// </summary>
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = [];
}
