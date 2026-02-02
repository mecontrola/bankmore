using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Services.CurrentAccount.Infrastructure.Services.DTOs;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;
using System.Text.RegularExpressions;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Feature: bankmore-foundation
/// Property 23: Data Export Completeness
/// **Validates: Requirements 12.2**
/// 
/// Property 23: Data Export Completeness
/// *For any* account data export request, the response should contain: personal data 
/// (name, masked document, account number, creation date), transaction history, 
/// and consent records, all in valid JSON format.
/// </summary>
public class DataExportServicePropertyTests : IDisposable
{
    private readonly BankMoreWriteDbContext _dbContext;
    private readonly Mock<ICurrentAccountRepository> _accountRepositoryMock;
    private readonly Mock<ILogger<DataExportService>> _loggerMock;
    private readonly DataExportService _service;

    public DataExportServicePropertyTests()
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


    #region Helper Methods

    /// <summary>
    /// List of valid CPF numbers for testing.
    /// These are mathematically valid CPFs that pass the Brazilian CPF checksum algorithm.
    /// </summary>
    private static readonly string[] ValidCpfs =
    [
        "12345678909",
        "98765432100",
        "11144477735",
        "52998224725",
        "71428793860"
    ];

    /// <summary>
    /// Generates a valid CPF from a byte seed.
    /// </summary>
    private static string GenerateValidCpf(byte seed)
    {
        return ValidCpfs[seed % ValidCpfs.Length];
    }

    /// <summary>
    /// Generates a valid account holder name from a byte seed.
    /// </summary>
    private static string GenerateName(byte seed)
    {
        var names = new[]
        {
            "João Silva",
            "Maria Santos",
            "Pedro Oliveira",
            "Ana Costa",
            "Carlos Ferreira",
            "Lucia Pereira",
            "Roberto Almeida",
            "Fernanda Lima",
            "Ricardo Souza",
            "Patricia Rocha"
        };
        return names[seed % names.Length];
    }

    /// <summary>
    /// Generates a valid password hash from a byte seed.
    /// </summary>
    private static string GeneratePasswordHash(byte seed)
    {
        return $"hashedPassword{seed:D3}_{Guid.NewGuid():N}";
    }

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
    /// Creates a valid CurrentAccount for testing.
    /// </summary>
    private static CurrentAccountEntity CreateValidAccount(byte cpfSeed, byte nameSeed, byte passwordSeed)
    {
        var cpf = GenerateValidCpf(cpfSeed);
        var name = GenerateName(nameSeed);
        var passwordHash = GeneratePasswordHash(passwordSeed);
        var document = Document.Create(cpf);
        return CurrentAccountEntity.Create(name, document, passwordHash);
    }

    /// <summary>
    /// Creates and saves a consent record for testing.
    /// </summary>
    private async Task<DataProcessingConsent> CreateAndSaveConsentAsync(
        Guid accountId, 
        byte legalBasisSeed, 
        byte purposeSeed, 
        byte ipSeed)
    {
        var consent = DataProcessingConsent.Create(
            accountId,
            GenerateLgpdLegalBasis(legalBasisSeed),
            GeneratePurpose(purposeSeed),
            GenerateIpAddress(ipSeed));

        await _dbContext.DataProcessingConsents.AddAsync(consent);
        await _dbContext.SaveChangesAsync();
        return consent;
    }

    #endregion


    #region Property 23: Data Export Completeness - Personal Data Fields

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export must contain the account holder's name.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysContainName(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        return !string.IsNullOrWhiteSpace(result.Account.Name) &&
               result.Account.Name == account.Name;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export must contain a masked document (CPF).
    /// The masked format should be XXX***XX (first 3 digits, 3 asterisks, last 2 digits).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysContainMaskedDocument(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Document should not be empty
        var hasDocument = !string.IsNullOrWhiteSpace(result.Account.Document);
        
        // Document should be masked (not the original 11-digit CPF)
        var isMasked = result.Account.Document.Contains("***");
        
        // Document should follow the masking pattern XXX***XX
        var maskedPattern = new Regex(@"^\d{3}\*{3}\d{2}$");
        var matchesPattern = maskedPattern.IsMatch(result.Account.Document);

        return hasDocument && isMasked && matchesPattern;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export must contain the account number.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysContainAccountNumber(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Account number should not be empty
        var hasAccountNumber = !string.IsNullOrWhiteSpace(result.Account.AccountNumber);
        
        // Account number should match the expected format XXXX-XXXXX
        var accountNumberPattern = new Regex(@"^\d{4}-\d{5}$");
        var matchesPattern = accountNumberPattern.IsMatch(result.Account.AccountNumber);
        
        // Account number should match the original
        var matchesOriginal = result.Account.AccountNumber == account.AccountNumber.Value;

        return hasAccountNumber && matchesPattern && matchesOriginal;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export must contain the account creation date.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysContainCreationDate(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Creation date should not be default
        var hasCreationDate = result.Account.CreatedAt != default;
        
        // Creation date should match the original account's creation date
        var matchesOriginal = result.Account.CreatedAt == account.CreatedAt;

        return hasCreationDate && matchesOriginal;
    }

    #endregion


    #region Property 23: Data Export Completeness - Transaction History

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export must contain transaction history (even if empty).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysContainTransactionHistory(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Transactions collection should never be null
        return result.Transactions != null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request with transactions, all transactions should be included.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool Export_WithTransactions_ShouldIncludeAllTransactions(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed,
        byte transactionCount)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        
        // Add a variable number of transactions (0-10)
        var numTransactions = transactionCount % 11;
        for (int i = 0; i < numTransactions; i++)
        {
            var amount = Money.Create((i + 1) * 100m);
            account.AddTransaction(TransactionType.Credit, amount, Guid.NewGuid().ToString(), $"Transaction {i + 1}");
        }

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // All transactions should be included
        return result.Transactions.Count == numTransactions;
    }

    #endregion

    #region Property 23: Data Export Completeness - Consent Records

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export must contain consent records (even if empty).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysContainConsentRecords(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Consents collection should never be null
        return result.Consents != null;
    }

    #endregion


    #region Property 23: Data Export Completeness - Format Version and Timestamp

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export format version must always be set.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysHaveFormatVersion(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Format version should not be empty
        var hasFormatVersion = !string.IsNullOrWhiteSpace(result.FormatVersion);
        
        // Format version should be a valid version string
        var isValidVersion = result.FormatVersion == "1.0";

        return hasFormatVersion && isValidVersion;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the export timestamp must always be set and valid.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldAlwaysHaveValidTimestamp(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var beforeExport = DateTime.UtcNow;
        
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();
        
        var afterExport = DateTime.UtcNow;

        // Timestamp should not be default
        var hasTimestamp = result.ExportTimestamp != default;
        
        // Timestamp should be within the export time window
        var isWithinRange = result.ExportTimestamp >= beforeExport && 
                           result.ExportTimestamp <= afterExport;
        
        // Timestamp should be a valid DateTime
        var isValidDateTime = result.ExportTimestamp > DateTime.MinValue && 
                             result.ExportTimestamp < DateTime.MaxValue;

        return hasTimestamp && isWithinRange && isValidDateTime;
    }

    #endregion

    #region Property 23: Data Export Completeness - Masked Document Format Consistency

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the masked document should follow the CPF masking pattern.
    /// The pattern is: first 3 digits visible, 3 asterisks, last 2 digits visible (XXX***XX).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_MaskedDocument_ShouldFollowCpfMaskingPattern(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var cpf = GenerateValidCpf(cpfSeed);
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Extract expected masked parts from original CPF
        var expectedFirst3 = cpf.Substring(0, 3);
        var expectedLast2 = cpf.Substring(9, 2);
        var expectedMasked = $"{expectedFirst3}***{expectedLast2}";

        // Masked document should match the expected pattern
        return result.Account.Document == expectedMasked;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the masked document should have exactly 8 characters.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_MaskedDocument_ShouldHaveCorrectLength(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Masked document should be exactly 8 characters (XXX***XX)
        return result.Account.Document.Length == 8;
    }

    #endregion


    #region Property 23: Data Export Completeness - Valid JSON Format

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, the result should be serializable to valid JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldBeSerializableToValidJson(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        try
        {
            // Serialize to JSON
            var json = JsonSerializer.Serialize(result);
            
            // JSON should not be empty
            var hasContent = !string.IsNullOrWhiteSpace(json);
            
            // Should be valid JSON (can be deserialized back)
            var deserialized = JsonSerializer.Deserialize<DataExportResult>(json);
            var canDeserialize = deserialized != null;

            return hasContent && canDeserialize;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request with transactions, the complete result 
    /// should be serializable to valid JSON with all transactions preserved.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool Export_WithTransactions_ShouldBeSerializableToValidJson(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed,
        byte transactionCount)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        
        // Add transactions
        var numTransactions = transactionCount % 6;
        for (int i = 0; i < numTransactions; i++)
        {
            var amount = Money.Create((i + 1) * 100m);
            account.AddTransaction(TransactionType.Credit, amount, Guid.NewGuid().ToString(), $"Transaction {i + 1}");
        }

        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        try
        {
            // Serialize to JSON
            var json = JsonSerializer.Serialize(result);
            
            // Should be valid JSON
            var hasContent = !string.IsNullOrWhiteSpace(json);
            
            // Should be deserializable
            var deserialized = JsonSerializer.Deserialize<DataExportResult>(json);
            var canDeserialize = deserialized != null;
            var transactionsPreserved = deserialized?.Transactions.Count == numTransactions;

            return hasContent && canDeserialize && transactionsPreserved;
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region Property 23: Data Export Completeness - Complete Export Validation

    /// <summary>
    /// Feature: bankmore-foundation, Property 23: Data Export Completeness
    /// **Validates: Requirements 12.2**
    /// 
    /// For any data export request, all required fields must be present and valid:
    /// - Personal data (name, masked document, account number, creation date)
    /// - Transaction history (even if empty)
    /// - Consent records (even if empty)
    /// - Valid JSON format (format version and timestamp)
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Export_ShouldContainAllRequiredFields(
        byte cpfSeed,
        byte nameSeed,
        byte passwordSeed)
    {
        var account = CreateValidAccount(cpfSeed, nameSeed, passwordSeed);
        _accountRepositoryMock
            .Setup(r => r.GetByIdAsync(account.AccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(account);

        var result = _service.ExportAccountDataAsync(account.AccountId).GetAwaiter().GetResult();

        // Personal data validation
        var hasName = !string.IsNullOrWhiteSpace(result.Account.Name);
        var hasMaskedDocument = !string.IsNullOrWhiteSpace(result.Account.Document) && 
                               result.Account.Document.Contains("***");
        var hasAccountNumber = !string.IsNullOrWhiteSpace(result.Account.AccountNumber);
        var hasCreationDate = result.Account.CreatedAt != default;

        // Transaction history validation (collection exists, even if empty)
        var hasTransactionHistory = result.Transactions != null;

        // Consent records validation (collection exists, even if empty)
        var hasConsentRecords = result.Consents != null;

        // Format validation
        var hasFormatVersion = !string.IsNullOrWhiteSpace(result.FormatVersion);
        var hasTimestamp = result.ExportTimestamp != default;

        return hasName && hasMaskedDocument && hasAccountNumber && hasCreationDate &&
               hasTransactionHistory && hasConsentRecords &&
               hasFormatVersion && hasTimestamp;
    }

    #endregion
}
