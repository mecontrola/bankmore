using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using FluentAssertions;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Entities;

/// <summary>
/// Unit tests for the DataProcessingConsent entity.
/// Tests the LGPD compliance consent management functionality.
/// **Validates: Requirements 12.1**
/// </summary>
public class DataProcessingConsentTests
{
    private static readonly Guid ValidAccountId = Guid.NewGuid();
    private const string ValidLegalBasis = "Consent";
    private const string ValidPurpose = "Account Management";
    private const string ValidIpAddress = "192.168.1.1";
    private const string ValidConsentText = "I agree to the terms and conditions.";

    #region Create Method Tests

    [Fact]
    public void Create_WithValidParameters_ShouldCreateConsent()
    {
        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress,
            ValidConsentText);

        // Assert
        consent.Should().NotBeNull();
        consent.AccountId.Should().Be(ValidAccountId);
        consent.LegalBasis.Should().Be(ValidLegalBasis);
        consent.Purpose.Should().Be(ValidPurpose);
        consent.IpAddress.Should().Be(ValidIpAddress);
        consent.ConsentText.Should().Be(ValidConsentText);
    }

    [Fact]
    public void Create_WithValidParameters_ShouldSetIsActiveToTrue()
    {
        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Assert
        consent.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Create_WithValidParameters_ShouldSetConsentDateToUtcNow()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;

        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        var afterCreation = DateTime.UtcNow;

        // Assert
        consent.ConsentDate.Should().BeOnOrAfter(beforeCreation);
        consent.ConsentDate.Should().BeOnOrBefore(afterCreation);
    }

    [Fact]
    public void Create_WithValidParameters_ShouldNotSetRevokedDate()
    {
        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Assert
        consent.RevokedDate.Should().BeNull();
    }

    [Fact]
    public void Create_WithNullConsentText_ShouldCreateConsentWithNullText()
    {
        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress,
            consentText: null);

        // Assert
        consent.ConsentText.Should().BeNull();
    }

    [Fact]
    public void Create_WithEmptyAccountId_ShouldThrowArgumentException()
    {
        // Act
        var act = () => DataProcessingConsent.Create(
            Guid.Empty,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithParameterName("accountId")
            .WithMessage("*AccountId cannot be empty*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidLegalBasis_ShouldThrowArgumentException(string? invalidLegalBasis)
    {
        // Act
        var act = () => DataProcessingConsent.Create(
            ValidAccountId,
            invalidLegalBasis!,
            ValidPurpose,
            ValidIpAddress);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithParameterName("legalBasis")
            .WithMessage("*LegalBasis cannot be null or empty*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidPurpose_ShouldThrowArgumentException(string? invalidPurpose)
    {
        // Act
        var act = () => DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            invalidPurpose!,
            ValidIpAddress);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithParameterName("purpose")
            .WithMessage("*Purpose cannot be null or empty*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidIpAddress_ShouldThrowArgumentException(string? invalidIpAddress)
    {
        // Act
        var act = () => DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            invalidIpAddress!);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithParameterName("ipAddress")
            .WithMessage("*IpAddress cannot be null or empty*");
    }

    #endregion

    #region Create with LgpdLegalBasis Enum Tests

    [Theory]
    [InlineData(LgpdLegalBasis.Consent)]
    [InlineData(LgpdLegalBasis.LegalObligation)]
    [InlineData(LgpdLegalBasis.ContractExecution)]
    [InlineData(LgpdLegalBasis.LegitimateInterest)]
    [InlineData(LgpdLegalBasis.CreditProtection)]
    public void Create_WithLgpdLegalBasisEnum_ShouldCreateConsentWithCorrectLegalBasis(LgpdLegalBasis legalBasis)
    {
        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            legalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Assert
        consent.LegalBasis.Should().Be(legalBasis.ToString());
    }

    [Fact]
    public void Create_WithLgpdLegalBasisEnum_ShouldSetAllFieldsCorrectly()
    {
        // Act
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            LgpdLegalBasis.Consent,
            ValidPurpose,
            ValidIpAddress,
            ValidConsentText);

        // Assert
        consent.AccountId.Should().Be(ValidAccountId);
        consent.LegalBasis.Should().Be("Consent");
        consent.Purpose.Should().Be(ValidPurpose);
        consent.IpAddress.Should().Be(ValidIpAddress);
        consent.ConsentText.Should().Be(ValidConsentText);
        consent.IsActive.Should().BeTrue();
    }

    #endregion

    #region Revoke Method Tests

    [Fact]
    public void Revoke_WhenActive_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        consent.Revoke();

        // Assert
        consent.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Revoke_WhenActive_ShouldSetRevokedDateToUtcNow()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        var beforeRevocation = DateTime.UtcNow;

        // Act
        consent.Revoke();

        var afterRevocation = DateTime.UtcNow;

        // Assert
        consent.RevokedDate.Should().NotBeNull();
        consent.RevokedDate!.Value.Should().BeOnOrAfter(beforeRevocation);
        consent.RevokedDate!.Value.Should().BeOnOrBefore(afterRevocation);
    }

    [Fact]
    public void Revoke_WhenAlreadyRevoked_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        consent.Revoke();

        // Act
        var act = () => consent.Revoke();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Consent is already revoked.");
    }

    #endregion

    #region GetLegalBasisEnum Method Tests

    [Theory]
    [InlineData("Consent", LgpdLegalBasis.Consent)]
    [InlineData("LegalObligation", LgpdLegalBasis.LegalObligation)]
    [InlineData("PublicPolicy", LgpdLegalBasis.PublicPolicy)]
    [InlineData("Research", LgpdLegalBasis.Research)]
    [InlineData("ContractExecution", LgpdLegalBasis.ContractExecution)]
    [InlineData("ExerciseOfRights", LgpdLegalBasis.ExerciseOfRights)]
    [InlineData("ProtectionOfLife", LgpdLegalBasis.ProtectionOfLife)]
    [InlineData("HealthProtection", LgpdLegalBasis.HealthProtection)]
    [InlineData("LegitimateInterest", LgpdLegalBasis.LegitimateInterest)]
    [InlineData("CreditProtection", LgpdLegalBasis.CreditProtection)]
    public void GetLegalBasisEnum_WithValidLegalBasis_ShouldReturnCorrectEnum(string legalBasis, LgpdLegalBasis expected)
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            legalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        var result = consent.GetLegalBasisEnum();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("consent")]
    [InlineData("CONSENT")]
    [InlineData("CoNsEnT")]
    public void GetLegalBasisEnum_WithCaseInsensitiveLegalBasis_ShouldReturnCorrectEnum(string legalBasis)
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            legalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        var result = consent.GetLegalBasisEnum();

        // Assert
        result.Should().Be(LgpdLegalBasis.Consent);
    }

    [Theory]
    [InlineData("InvalidBasis")]
    [InlineData("Unknown")]
    [InlineData("Custom")]
    public void GetLegalBasisEnum_WithInvalidLegalBasis_ShouldReturnNull(string legalBasis)
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            legalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        var result = consent.GetLegalBasisEnum();

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region IsValid Method Tests

    [Fact]
    public void IsValid_WhenActiveAndNotRevoked_ShouldReturnTrue()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        var result = consent.IsValid();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValid_WhenRevoked_ShouldReturnFalse()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        consent.Revoke();

        // Act
        var result = consent.IsValid();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WhenIsActiveFalseButNoRevokedDate_ShouldReturnFalse()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Manually set IsActive to false without setting RevokedDate
        consent.IsActive = false;

        // Act
        var result = consent.IsValid();

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region GetConsentAge Method Tests

    [Fact]
    public void GetConsentAge_ShouldReturnPositiveTimeSpan()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        var age = consent.GetConsentAge();

        // Assert
        age.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    #endregion

    #region GetRevocationAge Method Tests

    [Fact]
    public void GetRevocationAge_WhenNotRevoked_ShouldReturnNull()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        // Act
        var age = consent.GetRevocationAge();

        // Assert
        age.Should().BeNull();
    }

    [Fact]
    public void GetRevocationAge_WhenRevoked_ShouldReturnPositiveTimeSpan()
    {
        // Arrange
        var consent = DataProcessingConsent.Create(
            ValidAccountId,
            ValidLegalBasis,
            ValidPurpose,
            ValidIpAddress);

        consent.Revoke();

        // Act
        var age = consent.GetRevocationAge();

        // Assert
        age.Should().NotBeNull();
        age!.Value.Should().BeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    #endregion

    #region LGPD Legal Basis Coverage Tests

    [Fact]
    public void LgpdLegalBasis_ShouldHaveAllTenLegalBases()
    {
        // Assert
        var values = Enum.GetValues<LgpdLegalBasis>();
        values.Should().HaveCount(10);
    }

    [Fact]
    public void LgpdLegalBasis_ShouldContainAllRequiredBases()
    {
        // Assert
        Enum.IsDefined(LgpdLegalBasis.Consent).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.LegalObligation).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.PublicPolicy).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.Research).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.ContractExecution).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.ExerciseOfRights).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.ProtectionOfLife).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.HealthProtection).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.LegitimateInterest).Should().BeTrue();
        Enum.IsDefined(LgpdLegalBasis.CreditProtection).Should().BeTrue();
    }

    #endregion
}
