using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Services.DTOs;
using BankMore.Shared.Infrastructure.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Implementation of the data export service for LGPD data portability compliance.
/// Exports account data, transactions, and consents in a portable JSON format with sensitive data masked.
/// </summary>
/// <remarks>
/// Requirements: 12.2 - WHEN a user requests data export, THE System SHALL provide all personal data 
/// in a portable JSON format within 15 days.
/// Requirements: 12.3 - WHEN exporting data, THE System SHALL apply appropriate masking to sensitive fields.
/// </remarks>
public class DataExportService : IDataExportService
{
    private readonly ICurrentAccountRepository _accountRepository;
    private readonly BankMoreWriteDbContext _dbContext;
    private readonly ILogger<DataExportService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataExportService"/> class.
    /// </summary>
    /// <param name="accountRepository">The account repository for fetching account data.</param>
    /// <param name="dbContext">The database context for accessing consents.</param>
    /// <param name="logger">The logger instance.</param>
    public DataExportService(
        ICurrentAccountRepository accountRepository,
        BankMoreWriteDbContext dbContext,
        ILogger<DataExportService> logger)
    {
        ArgumentNullException.ThrowIfNull(accountRepository);
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);

        _accountRepository = accountRepository;
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DataExportResult> ExportAccountDataAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException("AccountId cannot be empty.", nameof(accountId));
        }

        _logger.LogInformation("Starting data export for account {AccountId}", accountId);

        // Fetch account with transactions
        var account = await _accountRepository.GetByIdAsync(accountId, cancellationToken);

        if (account == null)
        {
            _logger.LogWarning("Account not found for data export: {AccountId}", accountId);
            throw new InvalidOperationException($"Account with ID {accountId} not found.");
        }

        // Fetch consent records for the account
        var consents = await _dbContext.DataProcessingConsents
            .Where(c => c.AccountId == accountId)
            .OrderByDescending(c => c.ConsentDate)
            .ToListAsync(cancellationToken);

        // Build the export result with masked sensitive data
        var result = new DataExportResult
        {
            FormatVersion = "1.0",
            ExportTimestamp = DateTime.UtcNow,
            Account = new ExportedAccountInfo
            {
                AccountId = account.AccountId,
                AccountNumber = account.AccountNumber.Value,
                Name = account.Name,
                Document = DataMasker.MaskCpf(account.Document.Value) ?? string.Empty,
                IsActive = account.IsActive,
                CreatedAt = account.CreatedAt,
                UpdatedAt = account.UpdatedAt
            },
            Transactions = account.Transactions
                .OrderByDescending(t => t.TransactionDate)
                .Select(t => new ExportedTransaction
                {
                    Id = t.Id,
                    Type = t.Type.ToString(),
                    Amount = t.Amount.Amount,
                    Currency = t.Amount.Currency,
                    TransactionDate = t.TransactionDate,
                    Description = t.Description
                })
                .ToList(),
            Consents = consents
                .Select(c => new ExportedConsent
                {
                    Id = c.Id,
                    LegalBasis = c.LegalBasis,
                    Purpose = c.Purpose,
                    ConsentDate = c.ConsentDate,
                    RevokedDate = c.RevokedDate,
                    IsActive = c.IsActive,
                    IpAddress = MaskIpAddress(c.IpAddress)
                })
                .ToList()
        };

        _logger.LogInformation(
            "Data export completed for account {AccountId}: {TransactionCount} transactions, {ConsentCount} consents",
            accountId, result.Transactions.Count, result.Consents.Count);

        return result;
    }

    /// <summary>
    /// Masks an IP address for privacy protection.
    /// Shows only the first octet for IPv4 or first segment for IPv6.
    /// </summary>
    /// <param name="ipAddress">The IP address to mask.</param>
    /// <returns>The masked IP address.</returns>
    private static string MaskIpAddress(string ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return string.Empty;
        }

        // Handle IPv4 addresses (e.g., 192.168.1.1 -> 192.***.***.***)
        if (ipAddress.Contains('.'))
        {
            var parts = ipAddress.Split('.');
            if (parts.Length >= 1)
            {
                return $"{parts[0]}.***.***";
            }
        }

        // Handle IPv6 addresses (e.g., 2001:0db8:85a3:0000:0000:8a2e:0370:7334 -> 2001:***:***:***:***:***:***:***)
        if (ipAddress.Contains(':'))
        {
            var parts = ipAddress.Split(':');
            if (parts.Length >= 1)
            {
                return $"{parts[0]}:***:***:***";
            }
        }

        // Return masked version for unknown formats
        return "***";
    }
}
