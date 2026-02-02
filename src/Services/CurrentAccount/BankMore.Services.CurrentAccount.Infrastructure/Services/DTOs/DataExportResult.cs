using System.Text.Json.Serialization;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services.DTOs;

/// <summary>
/// Represents the result of a data export operation for LGPD compliance.
/// Contains all personal data, transaction history, and consent records in a portable format.
/// </summary>
/// <remarks>
/// Requirements: 12.2 - Provide all personal data in a portable JSON format.
/// Requirements: 12.3 - Apply appropriate masking to sensitive fields.
/// </remarks>
public class DataExportResult
{
    /// <summary>
    /// Gets or sets the format version of the export.
    /// </summary>
    [JsonPropertyName("formatVersion")]
    public string FormatVersion { get; set; } = "1.0";

    /// <summary>
    /// Gets or sets the UTC timestamp when the export was generated.
    /// </summary>
    [JsonPropertyName("exportTimestamp")]
    public DateTime ExportTimestamp { get; set; }

    /// <summary>
    /// Gets or sets the account information.
    /// </summary>
    [JsonPropertyName("account")]
    public ExportedAccountInfo Account { get; set; } = null!;

    /// <summary>
    /// Gets or sets the transaction history.
    /// </summary>
    [JsonPropertyName("transactions")]
    public IReadOnlyList<ExportedTransaction> Transactions { get; set; } = [];

    /// <summary>
    /// Gets or sets the consent records.
    /// </summary>
    [JsonPropertyName("consents")]
    public IReadOnlyList<ExportedConsent> Consents { get; set; } = [];
}

/// <summary>
/// Represents exported account information with sensitive data masked.
/// </summary>
public class ExportedAccountInfo
{
    /// <summary>
    /// Gets or sets the account identifier.
    /// </summary>
    [JsonPropertyName("accountId")]
    public Guid AccountId { get; set; }

    /// <summary>
    /// Gets or sets the account number.
    /// </summary>
    [JsonPropertyName("accountNumber")]
    public string AccountNumber { get; set; } = null!;

    /// <summary>
    /// Gets or sets the account holder's name.
    /// </summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    /// <summary>
    /// Gets or sets the masked document (CPF).
    /// </summary>
    [JsonPropertyName("document")]
    public string Document { get; set; } = null!;

    /// <summary>
    /// Gets or sets whether the account is active.
    /// </summary>
    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the account creation date.
    /// </summary>
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the last update date, if any.
    /// </summary>
    [JsonPropertyName("updatedAt")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Represents an exported transaction record.
/// </summary>
public class ExportedTransaction
{
    /// <summary>
    /// Gets or sets the transaction identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the transaction type (Credit or Debit).
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = null!;

    /// <summary>
    /// Gets or sets the transaction amount.
    /// </summary>
    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    /// <summary>
    /// Gets or sets the currency code.
    /// </summary>
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "BRL";

    /// <summary>
    /// Gets or sets the transaction date.
    /// </summary>
    [JsonPropertyName("transactionDate")]
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// Gets or sets the transaction description, if any.
    /// </summary>
    [JsonPropertyName("description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }
}

/// <summary>
/// Represents an exported consent record.
/// </summary>
public class ExportedConsent
{
    /// <summary>
    /// Gets or sets the consent identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the legal basis for data processing.
    /// </summary>
    [JsonPropertyName("legalBasis")]
    public string LegalBasis { get; set; } = null!;

    /// <summary>
    /// Gets or sets the purpose of data processing.
    /// </summary>
    [JsonPropertyName("purpose")]
    public string Purpose { get; set; } = null!;

    /// <summary>
    /// Gets or sets the consent date.
    /// </summary>
    [JsonPropertyName("consentDate")]
    public DateTime ConsentDate { get; set; }

    /// <summary>
    /// Gets or sets the revocation date, if applicable.
    /// </summary>
    [JsonPropertyName("revokedDate")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? RevokedDate { get; set; }

    /// <summary>
    /// Gets or sets whether the consent is currently active.
    /// </summary>
    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the masked IP address from which consent was given.
    /// </summary>
    [JsonPropertyName("ipAddress")]
    public string IpAddress { get; set; } = null!;
}
