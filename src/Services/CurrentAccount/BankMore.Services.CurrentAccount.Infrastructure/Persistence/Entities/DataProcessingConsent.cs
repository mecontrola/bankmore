namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;

/// <summary>
/// Represents a data processing consent record for LGPD (Lei Geral de Proteção de Dados) compliance.
/// Records user authorization for data processing with legal basis, purpose, and timestamp.
/// This entity supports the full lifecycle of consent management including creation, revocation, and audit.
/// </summary>
public class DataProcessingConsent
{
    /// <summary>
    /// Gets or sets the unique identifier for the consent record.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the account identifier this consent belongs to.
    /// Links the consent to a specific CurrentAccount.
    /// </summary>
    public Guid AccountId { get; set; }

    /// <summary>
    /// Gets or sets the legal basis for data processing as defined by LGPD.
    /// Examples: "Consent", "ContractExecution", "LegalObligation", "LegitimateInterest".
    /// </summary>
    public string LegalBasis { get; set; } = null!;

    /// <summary>
    /// Gets or sets the purpose of data processing.
    /// Describes why the data is being processed (e.g., "Account Management", "Transaction Processing", "Marketing").
    /// </summary>
    public string Purpose { get; set; } = null!;

    /// <summary>
    /// Gets or sets the UTC timestamp when consent was given.
    /// This is immutable once set and represents the exact moment of consent.
    /// </summary>
    public DateTime ConsentDate { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp when consent was revoked, if applicable.
    /// Null if the consent has not been revoked.
    /// </summary>
    public DateTime? RevokedDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the consent is currently active.
    /// False if the consent has been revoked or has expired.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the full text of the consent agreement.
    /// Contains the complete terms and conditions that the user agreed to.
    /// </summary>
    public string? ConsentText { get; set; }

    /// <summary>
    /// Gets or sets the IP address from which consent was given.
    /// Used for audit and compliance purposes.
    /// </summary>
    public string IpAddress { get; set; } = null!;

    /// <summary>
    /// Creates a new DataProcessingConsent record with the specified parameters.
    /// </summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="legalBasis">The legal basis for data processing (must be a valid LGPD legal basis).</param>
    /// <param name="purpose">The purpose of data processing.</param>
    /// <param name="ipAddress">The IP address from which consent was given.</param>
    /// <param name="consentText">Optional full text of the consent agreement.</param>
    /// <returns>A new DataProcessingConsent instance with IsActive set to true and ConsentDate set to current UTC time.</returns>
    /// <exception cref="ArgumentException">Thrown when accountId is empty, or legalBasis, purpose, or ipAddress is null or whitespace.</exception>
    public static DataProcessingConsent Create(
        Guid accountId,
        string legalBasis,
        string purpose,
        string ipAddress,
        string? consentText = null)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("AccountId cannot be empty.", nameof(accountId));

        if (string.IsNullOrWhiteSpace(legalBasis))
            throw new ArgumentException("LegalBasis cannot be null or empty.", nameof(legalBasis));

        if (string.IsNullOrWhiteSpace(purpose))
            throw new ArgumentException("Purpose cannot be null or empty.", nameof(purpose));

        if (string.IsNullOrWhiteSpace(ipAddress))
            throw new ArgumentException("IpAddress cannot be null or empty.", nameof(ipAddress));

        return new DataProcessingConsent
        {
            AccountId = accountId,
            LegalBasis = legalBasis,
            Purpose = purpose,
            ConsentDate = DateTime.UtcNow,
            IsActive = true,
            ConsentText = consentText,
            IpAddress = ipAddress
        };
    }

    /// <summary>
    /// Creates a new DataProcessingConsent record using a strongly-typed legal basis enum.
    /// </summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="legalBasis">The legal basis for data processing as an enum value.</param>
    /// <param name="purpose">The purpose of data processing.</param>
    /// <param name="ipAddress">The IP address from which consent was given.</param>
    /// <param name="consentText">Optional full text of the consent agreement.</param>
    /// <returns>A new DataProcessingConsent instance with IsActive set to true and ConsentDate set to current UTC time.</returns>
    /// <exception cref="ArgumentException">Thrown when accountId is empty, or purpose or ipAddress is null or whitespace.</exception>
    public static DataProcessingConsent Create(
        Guid accountId,
        LgpdLegalBasis legalBasis,
        string purpose,
        string ipAddress,
        string? consentText = null)
    {
        return Create(accountId, legalBasis.ToString(), purpose, ipAddress, consentText);
    }

    /// <summary>
    /// Revokes the consent, marking it as inactive and recording the revocation timestamp.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the consent is already revoked.</exception>
    public void Revoke()
    {
        if (!IsActive)
            throw new InvalidOperationException("Consent is already revoked.");

        IsActive = false;
        RevokedDate = DateTime.UtcNow;
    }

    /// <summary>
    /// Gets the legal basis as a strongly-typed enum value.
    /// </summary>
    /// <returns>The LgpdLegalBasis enum value if parsing succeeds; otherwise, null.</returns>
    public LgpdLegalBasis? GetLegalBasisEnum()
    {
        if (Enum.TryParse<LgpdLegalBasis>(LegalBasis, ignoreCase: true, out var result))
            return result;

        return null;
    }

    /// <summary>
    /// Checks if the consent is valid (active and not expired).
    /// </summary>
    /// <returns>True if the consent is active; otherwise, false.</returns>
    public bool IsValid() => IsActive && RevokedDate == null;

    /// <summary>
    /// Gets the duration since consent was given.
    /// </summary>
    /// <returns>The time span since consent was given.</returns>
    public TimeSpan GetConsentAge() => DateTime.UtcNow - ConsentDate;

    /// <summary>
    /// Gets the duration since consent was revoked, if applicable.
    /// </summary>
    /// <returns>The time span since revocation, or null if not revoked.</returns>
    public TimeSpan? GetRevocationAge() => RevokedDate.HasValue ? DateTime.UtcNow - RevokedDate.Value : null;
}
