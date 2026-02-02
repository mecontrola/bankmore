using System.Text.Json.Serialization;
using BankMore.Shared.Application.HAL;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// HAL response DTO for account balance query.
/// </summary>
public class BalanceResponse
{
    /// <summary>
    /// The unique identifier (GUID) of the account.
    /// </summary>
    [JsonPropertyName("accountId")]
    public Guid AccountId { get; set; }

    /// <summary>
    /// The account number in format XXXX-XXXXX.
    /// </summary>
    [JsonPropertyName("accountNumber")]
    public string AccountNumber { get; set; } = string.Empty;

    /// <summary>
    /// The account holder's name.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The current balance.
    /// </summary>
    [JsonPropertyName("balance")]
    public decimal Balance { get; set; }

    /// <summary>
    /// The currency code (default: BRL).
    /// </summary>
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "BRL";

    /// <summary>
    /// HAL links for HATEOAS navigation.
    /// </summary>
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = [];
}
