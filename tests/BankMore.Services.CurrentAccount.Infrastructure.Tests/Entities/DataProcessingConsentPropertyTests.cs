using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Entities;

/// <summary>
/// Feature: bankmore-foundation
/// Property 22: LGPD Consent Recording
/// **Validates: Requirements 12.1**
/// 
/// Property 22: LGPD Consent Recording
/// *For any* consent record, the legal basis must be one of the valid LGPD bases, 
/// and the consent date must be recorded. Additionally, AccountId must be set and 
/// Purpose must be provided.
/// </summary>
public class DataProcessingConsentPropertyTests
{
    #region Helper Methods

    /// <summary>
    /// Generates a non-empty string from a NonEmptyString, ensuring it's not null.
    /// </summary>
    private static string GetNonEmptyString(NonEmptyString value) => value.Get;

    /// <summary>
    /// Generates a valid LGPD legal basis from a byte seed.
    /// </summary>
    private static LgpdLegalBasis GenerateLgpdLegalBasis(byte seed)
    {
        var values = Enum.GetValues<LgpdLegalBasis>();
        return values[seed % values.Length];
    }

    /// <summary>
    /// Generates a valid purpose string from a byte seed.
    /// </summary>
    private static string GeneratePurpose(byte seed)
    {
        var purposes = new[]
        {
            "Account Management",
            "Transaction Processing",
            "Marketing Communications",
            "Credit Analysis",
            "Fraud Prevention",
            "Regulatory Compliance",
            "Customer Support",
            "Service Improvement"
        };
        return purposes[seed % purposes.Length];
    }

    /// <summary>
    /// Generates a valid IP address string from a byte seed.
    /// </summary>
    private static string GenerateIpAddress(byte seed)
    {
        return $"{seed}.{(seed + 1) % 256}.{(seed + 2) % 256}.{(seed + 3) % 256}";
    }

    /// <summary>
    /// Generates a valid non-empty GUID from a byte seed.
    /// </summary>
    private static Guid GenerateAccountId(byte seed)
    {
        var bytes = new byte[16];
        for (int i = 0; i < 16; i++)
        {
            bytes[i] = (byte)((seed + i) % 256);
        }
        // Ensure it's not Guid.Empty by setting at least one byte to non-zero
        if (bytes.All(b => b == 0))
        {
            bytes[0] = 1;
        }
        return new Guid(bytes);
    }

    #endregion

    #region Property 22: LGPD Consent Recording - Legal Basis Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created with a valid LgpdLegalBasis enum, the legal basis 
    /// should be stored as a valid LGPD basis string that can be parsed back to the enum.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_WithLgpdLegalBasisEnum_ShouldStoreValidLegalBasis(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        // Legal basis should be stored as the enum's string representation
        var storedLegalBasis = consent.LegalBasis;
        
        // Should be parseable back to a valid LgpdLegalBasis enum
        var isParseable = Enum.TryParse<LgpdLegalBasis>(storedLegalBasis, ignoreCase: true, out var parsedBasis);
        
        // The parsed value should match the original
        return isParseable && parsedBasis == legalBasis;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created with a string legal basis that matches a valid LGPD basis,
    /// GetLegalBasisEnum() should return the corresponding enum value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_WithValidStringLegalBasis_ShouldReturnCorrectEnum(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        // Create consent using string representation of the enum
        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis.ToString(),
            purpose,
            ipAddress);

        // GetLegalBasisEnum should return the correct enum value
        var enumValue = consent.GetLegalBasisEnum();
        
        return enumValue.HasValue && enumValue.Value == legalBasis;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any of the 10 valid LGPD legal bases, creating a consent record should succeed
    /// and the legal basis should be correctly stored.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_AllLgpdLegalBases_ShouldBeAccepted(byte accountIdSeed, byte purposeSeed, byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        // Test all 10 LGPD legal bases
        var allBases = Enum.GetValues<LgpdLegalBasis>();
        
        foreach (var legalBasis in allBases)
        {
            var consent = DataProcessingConsent.Create(
                accountId,
                legalBasis,
                purpose,
                ipAddress);

            // Each legal basis should be correctly stored
            if (consent.LegalBasis != legalBasis.ToString())
                return false;

            // GetLegalBasisEnum should return the correct value
            var enumValue = consent.GetLegalBasisEnum();
            if (!enumValue.HasValue || enumValue.Value != legalBasis)
                return false;
        }

        return true;
    }

    #endregion

    #region Property 22: LGPD Consent Recording - Consent Date Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created, the ConsentDate should be recorded and not be the default value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_Create_ShouldRecordConsentDate(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var beforeCreation = DateTime.UtcNow;

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        var afterCreation = DateTime.UtcNow;

        // ConsentDate should not be default
        var isNotDefault = consent.ConsentDate != default;
        
        // ConsentDate should be approximately current UTC time
        var isWithinRange = consent.ConsentDate >= beforeCreation && 
                           consent.ConsentDate <= afterCreation;

        return isNotDefault && isWithinRange;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record, the ConsentDate should be in UTC and represent a valid timestamp.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_ConsentDate_ShouldBeValidUtcTimestamp(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        // ConsentDate should be a valid DateTime (not MinValue or MaxValue)
        var isValidDateTime = consent.ConsentDate > DateTime.MinValue && 
                             consent.ConsentDate < DateTime.MaxValue;
        
        // ConsentDate should be close to current time (within 1 minute)
        var isRecentTimestamp = Math.Abs((DateTime.UtcNow - consent.ConsentDate).TotalMinutes) < 1;

        return isValidDateTime && isRecentTimestamp;
    }

    #endregion

    #region Property 22: LGPD Consent Recording - AccountId Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created with a valid AccountId, the AccountId should be correctly stored.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_Create_ShouldStoreAccountId(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        // AccountId should be correctly stored
        return consent.AccountId == accountId && consent.AccountId != Guid.Empty;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any attempt to create a consent record with an empty AccountId, 
    /// an ArgumentException should be thrown.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_WithEmptyAccountId_ShouldThrowException(
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        try
        {
            DataProcessingConsent.Create(
                Guid.Empty,
                legalBasis,
                purpose,
                ipAddress);
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "accountId";
        }
    }

    #endregion

    #region Property 22: LGPD Consent Recording - Purpose Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created with a valid purpose, the purpose should be correctly stored.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_Create_ShouldStorePurpose(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purposeStr = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purposeStr,
            ipAddress);

        // Purpose should be correctly stored and not empty
        return consent.Purpose == purposeStr && !string.IsNullOrWhiteSpace(consent.Purpose);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any attempt to create a consent record with null or empty purpose, 
    /// an ArgumentException should be thrown.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_WithNullOrEmptyPurpose_ShouldThrowException(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte ipSeed,
        byte purposeTypeSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        // Test different invalid purpose values
        var invalidPurposes = new string?[] { null, "", "   ", "\t", "\n" };
        var invalidPurpose = invalidPurposes[purposeTypeSeed % invalidPurposes.Length];

        try
        {
            DataProcessingConsent.Create(
                accountId,
                legalBasis,
                invalidPurpose!,
                ipAddress);
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "purpose";
        }
    }

    #endregion

    #region Property 22: LGPD Consent Recording - Complete Record Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created, all required fields should be properly set:
    /// valid AccountId, non-empty LegalBasis, non-empty Purpose, ConsentDate approximately 
    /// equal to current UTC time, IsActive = true, and non-empty IpAddress.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_Create_ShouldSetAllRequiredFields(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed,
        byte consentTextSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purposeStr = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);
        var consentTextStr = $"I agree to the terms and conditions for {purposeStr}. Consent ID: {consentTextSeed}";

        var beforeCreation = DateTime.UtcNow;

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purposeStr,
            ipAddress,
            consentTextStr);

        var afterCreation = DateTime.UtcNow;

        // Validate all required fields
        var hasValidAccountId = consent.AccountId == accountId && consent.AccountId != Guid.Empty;
        var hasValidLegalBasis = !string.IsNullOrWhiteSpace(consent.LegalBasis) && 
                                 consent.GetLegalBasisEnum().HasValue;
        var hasValidPurpose = !string.IsNullOrWhiteSpace(consent.Purpose) && 
                             consent.Purpose == purposeStr;
        var hasValidConsentDate = consent.ConsentDate != default &&
                                  consent.ConsentDate >= beforeCreation &&
                                  consent.ConsentDate <= afterCreation;
        var isActive = consent.IsActive;
        var hasValidIpAddress = !string.IsNullOrWhiteSpace(consent.IpAddress) && 
                               consent.IpAddress == ipAddress;
        var hasConsentText = consent.ConsentText == consentTextStr;
        var hasNoRevokedDate = consent.RevokedDate == null;

        return hasValidAccountId && hasValidLegalBasis && hasValidPurpose && 
               hasValidConsentDate && isActive && hasValidIpAddress && 
               hasConsentText && hasNoRevokedDate;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created, IsActive should be true by default.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_Create_ShouldSetIsActiveToTrue(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        return consent.IsActive;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record created, IpAddress should be stored correctly.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_Create_ShouldStoreIpAddress(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        return consent.IpAddress == ipAddress && !string.IsNullOrWhiteSpace(consent.IpAddress);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any attempt to create a consent record with null or empty IpAddress, 
    /// an ArgumentException should be thrown.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_WithNullOrEmptyIpAddress_ShouldThrowException(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipTypeSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);

        // Test different invalid IP address values
        var invalidIpAddresses = new string?[] { null, "", "   ", "\t", "\n" };
        var invalidIpAddress = invalidIpAddresses[ipTypeSeed % invalidIpAddresses.Length];

        try
        {
            DataProcessingConsent.Create(
                accountId,
                legalBasis,
                purpose,
                invalidIpAddress!);
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "ipAddress";
        }
    }

    #endregion

    #region Property 22: LGPD Consent Recording - Validity and Lifecycle

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any newly created consent record, IsValid() should return true.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_NewlyCreated_ShouldBeValid(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        return consent.IsValid();
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record that is revoked, IsValid() should return false.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_AfterRevocation_ShouldNotBeValid(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        consent.Revoke();

        return !consent.IsValid() && !consent.IsActive && consent.RevokedDate.HasValue;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 22: LGPD Consent Recording
    /// **Validates: Requirements 12.1**
    /// 
    /// For any consent record, GetConsentAge() should return a non-negative TimeSpan.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Consent_GetConsentAge_ShouldReturnNonNegativeTimeSpan(
        byte accountIdSeed,
        byte legalBasisSeed,
        byte purposeSeed,
        byte ipSeed)
    {
        var accountId = GenerateAccountId(accountIdSeed);
        var legalBasis = GenerateLgpdLegalBasis(legalBasisSeed);
        var purpose = GeneratePurpose(purposeSeed);
        var ipAddress = GenerateIpAddress(ipSeed);

        var consent = DataProcessingConsent.Create(
            accountId,
            legalBasis,
            purpose,
            ipAddress);

        var age = consent.GetConsentAge();

        return age >= TimeSpan.Zero;
    }

    #endregion
}
