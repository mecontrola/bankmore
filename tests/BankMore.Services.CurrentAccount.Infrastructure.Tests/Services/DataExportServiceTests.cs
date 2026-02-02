using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for DataExportService.
/// Tests verify LGPD data export functionality including data masking.
/// **Validates: Requirements 12.2, 12.3**
/// </summary>
public class DataExportServiceTests : IDisposable
{
    private readonly BankMoreWriteDbContext _dbContext;
    private readonly Mock<ICurrentAccountRepository> _accountRepositoryMock;
    private readonly Mock<ILogger<DataExportService>> _loggerMock;
    private readonly DataExportService _service;

    public DataExportServiceTests()
    {
        var options = new DbContextOptionsBuilder<BankMoreWriteDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new BankMoreWriteDbContext(options);
        _accountRepositoryMock = new Mock<ICurrentAccountRepository>();
        _loggerMock = new Mock<ILogger<DataExportService>>();
        _service = new DataExportService(_accountRepositoryMock.Object, _dbContext, _loggerMock.Object);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    private static CurrentAccountEntity CreateValidAccount(string cpf = "12345678909")
    {
        var document = Document.Create(cpf);
        return CurrentAccountEntity.Create("John Doe", document, "hashedPassword123");
    }

    private static CurrentAccountEntity CreateAccountWithTransactions()
    {
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(1000m), Guid.NewGuid().ToString(), "Initial deposit");
        account.AddTransaction(TransactionType.Debit, Money.Create(200m), Guid.NewGuid().ToString(), "Withdrawal");
        account.AddTransaction(TransactionType.Credit, Money.Create(500m), Guid.NewGuid().ToString(), "Transfer received");
        return account;
    }

    private async Task<DataProcessingConsent> CreateAndSaveConsent(Guid accountId, string purpose = "Account Management")
    {
        var consent = DataProcessingConsent.Create(
            accountId,
            LgpdLegalBasis.Consent,
            purpose,
            "192.168.1.100",
            "I agree to the terms and conditions.");

        await _dbContext.DataProcessingConsents.AddAsync(consent);
        await _dbContext.SaveChangesAsync();
        return consent;
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateService()
    {
        // Act
        var service = new DataExportService(_accountRepositoryMock.Object, _dbContext, _loggerMock.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullAccountRepository_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new DataExportService(null!, _dbContext, _loggerMock.Object);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullDbContext_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new DataExportService(_accountRepositoryMock.Object, null!, _loggerMock.Object);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new DataExportService(_accountRepositoryMock.Object, _dbContext, null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region ExportAccountDataAsync Tests

    [Fact]
    public async Task ExportAccountDataAsync_WithEmptyAccountId_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.ExportAccountDataAsync(Guid.Empty);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*AccountId cannot be empty*");
    }

    [Fact]
    public async Task ExportAccountDataAsync_WithNonExistentAccount_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var accountId = Guid.NewGuid();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(accountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CurrentAccountEntity?)null);

        // Act
        var action = async () => await _service.ExportAccountDataAsync(accountId);

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*Account with ID {accountId} not found*");
    }

    [Fact]
    public async Task ExportAccountDataAsync_WithValidAccount_ShouldReturnExportResult()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Should().NotBeNull();
        result.FormatVersion.Should().Be("1.0");
        result.ExportTimestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldIncludeAccountInfo()
    {
        // Arrange
        var account = CreateValidAccount("12345678909");
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Account.Should().NotBeNull();
        result.Account.AccountId.Should().Be(account.AccountId);
        result.Account.AccountNumber.Should().Be(account.AccountNumber.Value);
        result.Account.Name.Should().Be("John Doe");
        result.Account.IsActive.Should().BeTrue();
        result.Account.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldMaskCpfInAccountInfo()
    {
        // Arrange
        var account = CreateValidAccount("12345678909");
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        // CPF 12345678909 should be masked as 123***09
        result.Account.Document.Should().Be("123***09");
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldIncludeTransactions()
    {
        // Arrange
        var account = CreateAccountWithTransactions();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Transactions.Should().HaveCount(3);
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldIncludeTransactionDetails()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(1000m), Guid.NewGuid().ToString(), "Test deposit");
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        var transaction = result.Transactions.First();
        transaction.Type.Should().Be("Credit");
        transaction.Amount.Should().Be(1000m);
        transaction.Currency.Should().Be("BRL");
        transaction.Description.Should().Be("Test deposit");
        transaction.TransactionDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldOrderTransactionsByDateDescending()
    {
        // Arrange
        var account = CreateAccountWithTransactions();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        var dates = result.Transactions.Select(t => t.TransactionDate).ToList();
        dates.Should().BeInDescendingOrder();
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldIncludeConsents()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        await CreateAndSaveConsent(account.AccountId, "Account Management");
        await CreateAndSaveConsent(account.AccountId, "Marketing");

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Consents.Should().HaveCount(2);
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldIncludeConsentDetails()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        await CreateAndSaveConsent(account.AccountId, "Account Management");

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        var consent = result.Consents.First();
        consent.LegalBasis.Should().Be("Consent");
        consent.Purpose.Should().Be("Account Management");
        consent.IsActive.Should().BeTrue();
        consent.ConsentDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        consent.RevokedDate.Should().BeNull();
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldMaskIpAddressInConsents()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        await CreateAndSaveConsent(account.AccountId);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        // IP 192.168.1.100 should be masked as 192.***.***
        result.Consents.First().IpAddress.Should().Be("192.***.***");
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldOrderConsentsByDateDescending()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        await CreateAndSaveConsent(account.AccountId, "First Consent");
        await Task.Delay(10); // Ensure different timestamps
        await CreateAndSaveConsent(account.AccountId, "Second Consent");

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        var dates = result.Consents.Select(c => c.ConsentDate).ToList();
        dates.Should().BeInDescendingOrder();
    }

    [Fact]
    public async Task ExportAccountDataAsync_WithNoTransactions_ShouldReturnEmptyTransactionsList()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Transactions.Should().BeEmpty();
    }

    [Fact]
    public async Task ExportAccountDataAsync_WithNoConsents_ShouldReturnEmptyConsentsList()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Consents.Should().BeEmpty();
    }

    [Fact]
    public async Task ExportAccountDataAsync_WithRevokedConsent_ShouldIncludeRevokedDate()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var consent = await CreateAndSaveConsent(account.AccountId);
        consent.Revoke();
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        var exportedConsent = result.Consents.First();
        exportedConsent.IsActive.Should().BeFalse();
        exportedConsent.RevokedDate.Should().NotBeNull();
        exportedConsent.RevokedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ExportAccountDataAsync_WithInactiveAccount_ShouldStillExportData()
    {
        // Arrange
        var account = CreateValidAccount();
        account.AddTransaction(TransactionType.Credit, Money.Create(100m), Guid.NewGuid().ToString());
        account.Deactivate();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Account.IsActive.Should().BeFalse();
        result.Transactions.Should().HaveCount(1);
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldRespectCancellationToken()
    {
        // Arrange
        var account = CreateValidAccount();
        var cts = new CancellationTokenSource();
        cts.Cancel();

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act
        var action = async () => await _service.ExportAccountDataAsync(account.AccountId, cts.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    #endregion

    #region IP Address Masking Tests

    [Fact]
    public async Task ExportAccountDataAsync_ShouldMaskIPv4Address()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var consent = DataProcessingConsent.Create(
            account.AccountId,
            LgpdLegalBasis.Consent,
            "Test",
            "10.0.0.1");
        await _dbContext.DataProcessingConsents.AddAsync(consent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Consents.First().IpAddress.Should().Be("10.***.***");
    }

    [Fact]
    public async Task ExportAccountDataAsync_ShouldMaskIPv6Address()
    {
        // Arrange
        var account = CreateValidAccount();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var consent = DataProcessingConsent.Create(
            account.AccountId,
            LgpdLegalBasis.Consent,
            "Test",
            "2001:0db8:85a3:0000:0000:8a2e:0370:7334");
        await _dbContext.DataProcessingConsents.AddAsync(consent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert
        result.Consents.First().IpAddress.Should().Be("2001:***:***:***");
    }

    #endregion

    #region Data Completeness Tests (Property 23)

    [Fact]
    public async Task ExportAccountDataAsync_ShouldContainAllRequiredFields()
    {
        // Arrange
        var account = CreateAccountWithTransactions();
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        await CreateAndSaveConsent(account.AccountId);

        // Act
        var result = await _service.ExportAccountDataAsync(account.AccountId);

        // Assert - Verify all required fields per Property 23
        // Personal data
        result.Account.Name.Should().NotBeNullOrEmpty();
        result.Account.Document.Should().NotBeNullOrEmpty();
        result.Account.AccountNumber.Should().NotBeNullOrEmpty();
        result.Account.CreatedAt.Should().NotBe(default);

        // Transaction history
        result.Transactions.Should().NotBeNull();

        // Consent records
        result.Consents.Should().NotBeNull();

        // Valid JSON format (implicit - the object structure ensures this)
        result.FormatVersion.Should().NotBeNullOrEmpty();
        result.ExportTimestamp.Should().NotBe(default);
    }

    #endregion
}
