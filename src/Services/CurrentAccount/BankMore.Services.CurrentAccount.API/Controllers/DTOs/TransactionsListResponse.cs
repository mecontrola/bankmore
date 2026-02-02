using System.Text.Json.Serialization;
using BankMore.Shared.Application.HAL;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// HAL response DTO for paginated transaction list.
/// </summary>
public class TransactionsListResponse
{
    /// <summary>
    /// The current page number (1-based).
    /// </summary>
    [JsonPropertyName("page")]
    public int Page { get; set; }

    /// <summary>
    /// The number of items per page.
    /// </summary>
    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }

    /// <summary>
    /// The total number of transactions across all pages.
    /// </summary>
    [JsonPropertyName("totalCount")]
    public int TotalCount { get; set; }

    /// <summary>
    /// The total number of pages.
    /// </summary>
    [JsonPropertyName("totalPages")]
    public int TotalPages { get; set; }

    /// <summary>
    /// HAL links for HATEOAS navigation (pagination).
    /// </summary>
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = [];

    /// <summary>
    /// Embedded transaction resources.
    /// </summary>
    [JsonPropertyName("_embedded")]
    public TransactionsEmbedded Embedded { get; set; } = new();
}

/// <summary>
/// Embedded transactions container for HAL response.
/// </summary>
public class TransactionsEmbedded
{
    /// <summary>
    /// The list of transaction items.
    /// </summary>
    [JsonPropertyName("transactions")]
    public List<TransactionItemResponse> Transactions { get; set; } = [];
}

/// <summary>
/// Individual transaction item in the list response.
/// </summary>
public class TransactionItemResponse
{
    /// <summary>
    /// The unique transaction identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// The transaction type ('C' for Credit, 'D' for Debit).
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The transaction amount.
    /// </summary>
    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    /// <summary>
    /// The currency code (default: BRL).
    /// </summary>
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "BRL";

    /// <summary>
    /// The date and time when the transaction occurred.
    /// </summary>
    [JsonPropertyName("transactionDate")]
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// The optional description of the transaction.
    /// </summary>
    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }

    /// <summary>
    /// HAL links for this transaction item.
    /// </summary>
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = [];
}
