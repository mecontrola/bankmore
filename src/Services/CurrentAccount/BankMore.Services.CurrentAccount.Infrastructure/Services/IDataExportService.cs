using BankMore.Services.CurrentAccount.Infrastructure.Services.DTOs;

namespace BankMore.Services.CurrentAccount.Infrastructure.Services;

/// <summary>
/// Interface for data export service operations for LGPD data portability compliance.
/// Provides functionality to export account data in a portable JSON format.
/// </summary>
/// <remarks>
/// Requirements: 12.2 - WHEN a user requests data export, THE System SHALL provide all personal data 
/// in a portable JSON format within 15 days.
/// Requirements: 12.3 - WHEN exporting data, THE System SHALL apply appropriate masking to sensitive fields.
/// </remarks>
public interface IDataExportService
{
    /// <summary>
    /// Exports all account data for LGPD data portability compliance.
    /// </summary>
    /// <param name="accountId">The unique identifier of the account to export.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>A DataExportResult containing all account data with sensitive fields masked.</returns>
    /// <exception cref="ArgumentException">Thrown when accountId is empty.</exception>
    Task<DataExportResult> ExportAccountDataAsync(Guid accountId, CancellationToken cancellationToken = default);
}
